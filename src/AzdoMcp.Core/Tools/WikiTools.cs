using System.Text;
using System.Text.Json.Nodes;
using AzdoMcp.Core.Azdo;
using static AzdoMcp.Core.Tools.WorkItemReadTools;

namespace AzdoMcp.Core.Tools;

/// <summary>What was checked before a wiki change: the pages it touches and the links it breaks.</summary>
/// <param name="Subpages">Paths of all subpages that move or are deleted with the page.</param>
/// <param name="Links">Pages with links that no longer fit after a move; null when not searched.</param>
internal sealed record WikiPlan(IReadOnlyList<string> Subpages, WikiLinkReport? Links = null);

/// <summary>
/// Groups "Read wiki" and "Write wiki": pages of the project wiki through the REST API. Code wikis are edited through Git
/// and never touched. Every write is checked first and read back afterwards.
/// </summary>
internal static class WikiTools
{
    /// <summary>Characters of page content per answer; longer pages come in parts.</summary>
    public const int MaxAnswer = 100_000;

    /// <summary>Largest page Azure DevOps accepts.</summary>
    public const int MaxPageBytes = 18 * 1024 * 1024;

    private const int MaxListed = 2000;
    private const int MaxNamed = 10;

    public static IEnumerable<ToolDefinition> All()
    {
        yield return new("get_wiki_pages", ToolGroup.WikiRead,
            "Lists the pages of the project wiki below a path. Code wikis are not covered (edit them through Git).",
            Schema.Create()
                .Str("path", "List the pages below this page (default / = whole wiki)")
                .Bool("recursive", "All levels (default: only the next level)")
                .Project().Build(),
            List);
        yield return new("get_wiki_page", ToolGroup.WikiRead,
            "Reads a page of the project wiki with its Markdown content and version. The version is needed to replace, move or delete the page; "
            + "it is only returned when the content is complete. Long pages come in parts: read on with fromLine.",
            Schema.Create()
                .Str("path", "Page path as shown in the wiki tree, e.g. /Guides/Setup", required: true)
                .Int("fromLine", "First line to return (default 1)")
                .Int("maxLines", "At most this many lines")
                .Project().Build(),
            Get);
        yield return new("create_wiki_page", ToolGroup.WikiWrite,
            "Creates a page in the project wiki. Never overwrites: an existing page is an error (use update_wiki_page). The parent page must exist.",
            Schema.Create()
                .Str("path", "Path of the new page, e.g. /Guides/Setup; the last part is the title", required: true)
                .Str("content", "Content (Markdown)", required: true)
                .Str("comment", "Comment in the page history")
                .Project().Build(),
            Create);
        yield return new("update_wiki_page", ToolGroup.WikiWrite,
            "Changes a page of the project wiki. Prefer \"edits\" for small changes: each oldText must occur exactly once, otherwise nothing is changed. "
            + "To replace the whole page give \"content\" and the \"version\" from get_wiki_page. If somebody changed the page in the meantime, nothing is overwritten.",
            Schema.Create()
                .Str("path", "Page path", required: true)
                .ObjArray("edits", "Text replacements, applied in order: [{ \"oldText\": exact text on the page, \"newText\": replacement }]", "oldText", "newText")
                .Str("content", "New content of the whole page (Markdown); needs version")
                .Str("version", "Version from get_wiki_page; required with content")
                .Str("comment", "Comment in the page history")
                .Project().Build(),
            Update);
        yield return new("move_wiki_page", ToolGroup.WikiWrite,
            "Moves or renames a page of the project wiki with its subpages, or changes its position. To rename, give a newPath with the same parent and a new title. "
            + "Links are not changed: affectedLinks in the result names pages whose links no longer fit – correct them with update_wiki_page. Links in work items are not checked.",
            Schema.Create()
                .Str("path", "Current page path", required: true)
                .Str("version", "Version from get_wiki_page", required: true)
                .Str("newPath", "New page path; must not exist, its parent must exist")
                .Int("newOrder", "New position among the pages of the same parent, 0 = first")
                .Str("comment", "Comment in the page history")
                .Project().Build(),
            Move);
        yield return new("delete_wiki_page", ToolGroup.WikiWrite,
            "Deletes a page of the project wiki. Azure DevOps deletes all subpages with it: if there are any, the call is refused and names them unless includeSubpages is true. "
            + "Set includeSubpages only when the user wants the subpages deleted too.",
            Schema.Create()
                .Str("path", "Page path", required: true)
                .Str("version", "Version from get_wiki_page", required: true)
                .Bool("includeSubpages", "Also delete all subpages (default false)")
                .Str("comment", "Comment in the page history")
                .Project().Build(),
            Delete);
    }

    /// <summary>Checks the request and describes it for the approval; what cannot work throws before the user is asked.</summary>
    internal static async Task<string> ApprovalSummaryAsync(string tool, ToolArgs args, AzdoClient? client, CancellationToken ct)
    {
        var wiki = await WikiClient.OpenAsync(client ?? throw new InvalidOperationException("Tool needs a connection."), ct).ConfigureAwait(false);
        switch (tool)
        {
            case "create_wiki_page":
                var (path, content) = await PrepareCreateAsync(wiki, args, ct).ConfigureAwait(false);
                return $"new page {path}, {Lines(content).Length} lines: “{Excerpt(content)}”";
            case "update_wiki_page":
                var (page, text) = await PrepareUpdateAsync(wiki, args, ct).ConfigureAwait(false);
                var added = Without(Lines(text), Lines(page.Content));
                var removed = Without(Lines(page.Content), Lines(text));
                return $"page {page.Path}: {added.Count} lines added, {removed.Count} removed"
                    + (added.Count > 0 ? $"; new: “{Excerpt(string.Join('\n', added))}”" : "")
                    + (removed.Count > 0 ? $"; removed: “{Excerpt(string.Join('\n', removed))}”" : "");
            case "move_wiki_page":
                var move = await PrepareMoveAsync(wiki, args, ct).ConfigureAwait(false);
                args.Approved = move.Plan;
                return (move.IsMove ? $"{move.Page.Path} → {move.NewPath}" : $"{move.Page.Path}: position {move.NewOrder}")
                    + $", {move.Plan.Subpages.Count} subpages"
                    + (move.Plan.Links is { } l ? $", links to correct on {l.Pages.Count} pages{(l.Complete ? "" : " (not all pages checked)")}" : "");
            default:
                var (target, plan) = await PrepareDeleteAsync(wiki, args, ct).ConfigureAwait(false);
                args.Approved = plan;
                return plan.Subpages.Count == 0
                    ? $"delete {target.Path}, no subpages"
                    : $"delete {target.Path} and {plan.Subpages.Count} subpages: {Names(plan.Subpages)}";
        }
    }

    private static async Task<string> List(ToolInvocation t)
    {
        var path = t.Args.String("path") is { Length: > 0 } p ? WikiPath.Parse(p) : "/";
        var wiki = await WikiClient.OpenAsync(t.Azdo, t.CancellationToken).ConfigureAwait(false);
        var tree = await wiki.TreeAsync(path, t.Args.Bool("recursive"), t.CancellationToken).ConfigureAwait(false)
            ?? throw await wiki.MissingAsync(path, t.CancellationToken).ConfigureAwait(false);
        var pages = new JsonArray(tree.Take(MaxListed).Select(x => (JsonNode)new JsonObject
        {
            ["path"] = x.Path,
            ["id"] = x.Id,
            ["hasSubpages"] = x.IsParent,
        }).ToArray());
        return Output(Shape.Envelope("pages", pages, tree.Count, tree.Count > MaxListed));
    }

    private static async Task<string> Get(ToolInvocation t)
    {
        var from = t.Args.IntOr("fromLine", 1);
        var max = t.Args.IntOr("maxLines", int.MaxValue);
        var path = WikiPath.Parse(t.Args.RequiredString("path"));
        var wiki = await WikiClient.OpenAsync(t.Azdo, t.CancellationToken).ConfigureAwait(false);
        var page = await wiki.RequirePageAsync(path, t.CancellationToken).ConfigureAwait(false);

        var lines = page.Content.Split('\n');
        if (from > lines.Length)
        {
            throw new ToolArgumentException($"“fromLine” is {from}, but the page has only {lines.Length} lines.");
        }

        var part = new List<string>();
        var size = 0;
        foreach (var line in lines.Skip(from - 1).Take(max))
        {
            size += line.Length + 1;
            if (part.Count > 0 && size > MaxAnswer)
            {
                break;
            }

            part.Add(line);
        }

        var next = from + part.Count;
        var complete = from == 1 && next > lines.Length;
        var result = new JsonObject
        {
            ["path"] = page.Path,
            ["id"] = page.Id,
            ["url"] = page.Url,
            ["lines"] = lines.Length,
            ["content"] = string.Join('\n', part),
            ["complete"] = complete,
        };
        if (complete)
        {
            result["version"] = page.Version;
        }
        else
        {
            result["fromLine"] = from;
            result["nextLine"] = next <= lines.Length ? next : null;
            result["notes"] = new JsonArray("Only a part of the page, therefore no version. Change it with “edits” in update_wiki_page.");
        }

        return Output(result);
    }

    private static async Task<(string Path, string Content)> PrepareCreateAsync(WikiClient wiki, ToolArgs args, CancellationToken ct)
    {
        var path = WikiPath.Parse(args.RequiredString("path"), writing: true);
        var content = args.String("content") ?? throw new ToolArgumentException("Parameter “content” is missing.");
        CheckSize(content);
        if (await wiki.PageAsync(path, ct).ConfigureAwait(false) is { } existing)
        {
            throw new ToolArgumentException($"Page “{existing.Path}” already exists – use update_wiki_page.");
        }

        await RequireParentAsync(wiki, path, ct).ConfigureAwait(false);
        return (path, content);
    }

    private static async Task<string> Create(ToolInvocation t)
    {
        var ct = t.CancellationToken;
        var wiki = await WikiClient.OpenAsync(t.Azdo, ct).ConfigureAwait(false);
        var (path, content) = await PrepareCreateAsync(wiki, t.Args, ct).ConfigureAwait(false);
        var page = await WriteAsync(
            () => wiki.PutAsync(path, content, null, Comment(t.Args, "Created"), ct),
            _ => SavedAsync(wiki, path, content, ct)).ConfigureAwait(false);
        return Output(Written(page, $"Page {page.Path} created."));
    }

    private static async Task<(WikiPage Page, string Content)> PrepareUpdateAsync(WikiClient wiki, ToolArgs args, CancellationToken ct)
    {
        var path = WikiPath.Parse(args.RequiredString("path"), writing: true);
        var edits = args.ObjectList("edits");
        var content = args.String("content");
        if ((content is null) == (edits.Count == 0))
        {
            throw new ToolArgumentException("Give either “edits” or “content” (with “version”).");
        }

        if (content is not null && !args.Has("version"))
        {
            throw new ToolArgumentException("Replacing the whole page needs “version” – read the page with get_wiki_page first.");
        }

        var page = await wiki.RequirePageAsync(path, ct).ConfigureAwait(false);
        CheckVersion(page, args.String("version"));
        var text = content ?? Apply(page.Content, edits);
        if (string.Equals(text, page.Content, StringComparison.Ordinal))
        {
            throw new ToolArgumentException("Nothing to change: the page already has this content.");
        }

        CheckSize(text);
        return (page, text);
    }

    private static async Task<string> Update(ToolInvocation t)
    {
        var ct = t.CancellationToken;
        var wiki = await WikiClient.OpenAsync(t.Azdo, ct).ConfigureAwait(false);
        var (page, content) = await PrepareUpdateAsync(wiki, t.Args, ct).ConfigureAwait(false);
        var saved = await WriteAsync(
            () => wiki.PutAsync(page.Path, content, page.Version, Comment(t.Args, "Changed"), ct),
            _ => SavedAsync(wiki, page.Path, content, ct)).ConfigureAwait(false);
        return Output(Written(saved, $"Page {saved.Path} changed."));
    }

    private sealed record MovePlan(WikiPage Page, string NewPath, int? NewOrder, WikiPlan Plan)
    {
        public bool IsMove => !string.Equals(Page.Path, NewPath, StringComparison.Ordinal);
    }

    private static async Task<MovePlan> PrepareMoveAsync(WikiClient wiki, ToolArgs args, CancellationToken ct)
    {
        var path = WikiPath.Parse(args.RequiredString("path"), writing: true);
        var version = args.RequiredString("version");
        var order = args.Int("newOrder");
        if (order < 0)
        {
            throw new ToolArgumentException("“newOrder” must be 0 or more.");
        }

        var given = args.String("newPath");
        if (given is null && order is null)
        {
            throw new ToolArgumentException("Nothing to change: give “newPath” or “newOrder”.");
        }

        var page = await wiki.RequirePageAsync(path, ct).ConfigureAwait(false);
        CheckVersion(page, version);
        var newPath = given is null ? page.Path : WikiPath.Parse(given, writing: true);
        var isMove = !string.Equals(newPath, page.Path, StringComparison.Ordinal);
        if (!isMove && order is null)
        {
            throw new ToolArgumentException("Nothing to change: the page is already there.");
        }

        var subpages = await wiki.SubpagesAsync(page.Path, ct).ConfigureAwait(false);
        if (!isMove)
        {
            return new MovePlan(page, newPath, order, new WikiPlan(subpages));
        }

        if (WikiPath.IsBelow(newPath, page.Path))
        {
            throw new ToolArgumentException("A page cannot be moved below itself.");
        }

        foreach (var sub in subpages)
        {
            WikiPath.CheckLength(WikiPath.Map(sub, page.Path, newPath));
        }

        // On a server that ignores case, a pure case change finds the page itself.
        if (await wiki.PageAsync(newPath, ct).ConfigureAwait(false) is { } existing && !string.Equals(existing.Path, page.Path, StringComparison.Ordinal)
            && !string.Equals(newPath, page.Path, StringComparison.OrdinalIgnoreCase))
        {
            throw new ToolArgumentException($"Page “{existing.Path}” already exists – nothing moved.");
        }

        await RequireParentAsync(wiki, newPath, ct).ConfigureAwait(false);
        var links = args.Approved?.Links ?? await WikiLinks.FindAsync(wiki, page.Path, newPath, ct).ConfigureAwait(false);
        return new MovePlan(page, newPath, order, new WikiPlan(subpages, links));
    }

    private static async Task<string> Move(ToolInvocation t)
    {
        var ct = t.CancellationToken;
        var wiki = await WikiClient.OpenAsync(t.Azdo, ct).ConfigureAwait(false);
        var m = await PrepareMoveAsync(wiki, t.Args, ct).ConfigureAwait(false);
        CheckApproved(t.Args.Approved, m.Plan);

        var old = m.Page.Path;
        var moved = await WriteAsync(
            () => wiki.MoveAsync(old, m.NewPath, m.NewOrder, m.Page.Version!, Comment(t.Args, "Moved"), ct),
            async answerLost =>
            {
                var now = await wiki.PageAsync(m.NewPath, ct).ConfigureAwait(false);
                if (now is null || !SameText(now.Content, m.Page.Content))
                {
                    return null;
                }

                if (!m.IsMove)
                {
                    // The server may limit the position; only without an answer does the order have to prove the change.
                    return !answerLost || m.NewOrder == now.Order ? now : null;
                }

                var left = await wiki.PageAsync(old, ct).ConfigureAwait(false);
                return left is null || !string.Equals(left.Path, old, StringComparison.Ordinal) ? now : null;
            }).ConfigureAwait(false);

        if (m.IsMove)
        {
            var arrived = (await wiki.SubpagesAsync(m.NewPath, ct).ConfigureAwait(false)).ToHashSet(StringComparer.Ordinal);
            var lost = m.Plan.Subpages.Select(s => WikiPath.Map(s, old, m.NewPath)).Where(s => !arrived.Contains(s)).ToList();
            if (lost.Count > 0)
            {
                throw new AzdoApiException(AzdoErrorKind.Other, null, $"Page moved to {m.NewPath}, but {lost.Count} subpages are not there: {Names(lost)}. Check the wiki.");
            }
        }

        var result = Written(moved, m.IsMove ? $"Page {old} moved to {m.NewPath}." : $"Position of {old} changed.");
        result["order"] = moved.Order;
        result["subpagesMoved"] = m.IsMove ? m.Plan.Subpages.Count : 0;
        if (m.Plan.Links is { } links)
        {
            result["affectedLinks"] = new JsonArray(links.Pages.Select(p => (JsonNode)new JsonObject { ["page"] = p.Page, ["links"] = Shape.Strings(p.Links) }).ToArray());
            result["linkCheckComplete"] = links.Complete;
            result["notes"] = new JsonArray("Links were not changed. Links in work items were not checked.");
        }

        return Output(result);
    }

    private static async Task<(WikiPage Page, WikiPlan Plan)> PrepareDeleteAsync(WikiClient wiki, ToolArgs args, CancellationToken ct)
    {
        var path = WikiPath.Parse(args.RequiredString("path"), writing: true);
        var version = args.RequiredString("version");
        var page = await wiki.RequirePageAsync(path, ct).ConfigureAwait(false);
        CheckVersion(page, version);
        var subpages = await wiki.SubpagesAsync(page.Path, ct).ConfigureAwait(false);
        if (subpages.Count > 0 && !args.Bool("includeSubpages"))
        {
            throw new ToolArgumentException(
                $"Page “{page.Path}” has {subpages.Count} subpages that would be deleted too: {Names(subpages)}. Nothing deleted. Set includeSubpages only if the user wants that.");
        }

        return (page, new WikiPlan(subpages));
    }

    private static async Task<string> Delete(ToolInvocation t)
    {
        var ct = t.CancellationToken;
        var wiki = await WikiClient.OpenAsync(t.Azdo, ct).ConfigureAwait(false);
        var (page, plan) = await PrepareDeleteAsync(wiki, t.Args, ct).ConfigureAwait(false);
        CheckApproved(t.Args.Approved, plan);
        await WriteAsync(
            () => wiki.DeleteAsync(page.Path, page.Version!, Comment(t.Args, "Deleted"), ct),
            async _ => await wiki.PageAsync(page.Path, ct).ConfigureAwait(false) is null ? page : null).ConfigureAwait(false);
        return Output(new JsonObject
        {
            ["deleted"] = Shape.Strings(plan.Subpages.Prepend(page.Path)),
            ["message"] = $"Page {page.Path} deleted" + (plan.Subpages.Count == 0 ? "." : $" with {plan.Subpages.Count} subpages."),
        });
    }

    /// <summary>
    /// Sends one change and reads the result back. A lost answer is never repeated: the page is read once
    /// and the caller learns whether the change arrived. <paramref name="check"/> gets true when the answer was lost.
    /// </summary>
    private static async Task<WikiPage> WriteAsync(Func<Task> send, Func<bool, Task<WikiPage?>> check)
    {
        AzdoApiException? lost = null;
        try
        {
            await send().ConfigureAwait(false);
        }
        catch (AzdoApiException ex) when (ex.Kind == AzdoErrorKind.Conflict)
        {
            throw new AzdoApiException(ex.Kind, ex.StatusCode, "The page was changed in the meantime – nothing overwritten. Read it again with get_wiki_page. " + ex.Message);
        }
        catch (AzdoApiException ex) when (ex.Kind is AzdoErrorKind.Timeout or AzdoErrorKind.Unreachable || ex.StatusCode >= 500)
        {
            lost = ex;
        }

        WikiPage? page;
        try
        {
            page = await check(lost is not null).ConfigureAwait(false);
        }
        catch (AzdoApiException ex)
        {
            throw new AzdoApiException(ex.Kind, ex.StatusCode, lost is null
                ? $"Sent, but the check failed: {ex.Message} Read the page before you change it again."
                : $"Outcome unclear – read the page before you try again. {lost.Message}");
        }

        return page ?? throw (lost is null
            ? new AzdoApiException(AzdoErrorKind.Other, null, "Azure DevOps accepted the change, but the wiki does not show it as sent. Read the page and check it.")
            : new AzdoApiException(lost.Kind, lost.StatusCode, $"The change has not arrived so far – read the page before you try again. {lost.Message}"));
    }

    private static async Task<WikiPage?> SavedAsync(WikiClient wiki, string path, string content, CancellationToken ct) =>
        await wiki.PageAsync(path, ct).ConfigureAwait(false) is { } p && SameText(p.Content, content) ? p : null;

    /// <summary>Equal apart from line endings and trailing line breaks.</summary>
    private static bool SameText(string a, string b) =>
        string.Equals(a.ReplaceLineEndings("\n").TrimEnd('\n'), b.ReplaceLineEndings("\n").TrimEnd('\n'), StringComparison.Ordinal);

    internal static string Apply(string content, IReadOnlyList<JsonObject> edits)
    {
        var windows = content.Contains("\r\n", StringComparison.Ordinal);
        for (var i = 0; i < edits.Count; i++)
        {
            if (Shape.Str(edits[i]["oldText"]) is not { Length: > 0 } oldText || Shape.Str(edits[i]["newText"]) is not { } newText)
            {
                throw new ToolArgumentException($"Edit {i + 1} needs “oldText” and “newText”. Nothing changed.");
            }

            if (windows)
            {
                oldText = oldText.ReplaceLineEndings("\r\n");
                newText = newText.ReplaceLineEndings("\r\n");
            }

            var at = content.IndexOf(oldText, StringComparison.Ordinal);
            if (at < 0)
            {
                throw new ToolArgumentException($"Edit {i + 1}: “oldText” is not on the page. Nothing changed – read the page again.");
            }

            if (content.IndexOf(oldText, at + 1, StringComparison.Ordinal) >= 0)
            {
                throw new ToolArgumentException($"Edit {i + 1}: “oldText” occurs more than once. Nothing changed – give more surrounding text.");
            }

            content = string.Concat(content.AsSpan(0, at), newText, content.AsSpan(at + oldText.Length));
        }

        return content;
    }

    private static async Task RequireParentAsync(WikiClient wiki, string path, CancellationToken ct)
    {
        var parent = WikiPath.Parent(path);
        if (parent != "/" && await wiki.PageAsync(parent, ct).ConfigureAwait(false) is null)
        {
            throw new ToolArgumentException($"The parent page “{parent}” does not exist – create it first.");
        }
    }

    private static void CheckVersion(WikiPage page, string? version)
    {
        if (page.Version is null)
        {
            throw new AzdoApiException(AzdoErrorKind.Other, null, "The server gave no version for the page – not changed, because a change by somebody else could be overwritten.");
        }

        if (version is not null && !string.Equals(version.Trim().Trim('"'), page.Version, StringComparison.Ordinal))
        {
            throw new AzdoApiException(AzdoErrorKind.Conflict, null, $"Page “{page.Path}” was changed in the meantime – nothing changed. Read it again with get_wiki_page.");
        }
    }

    /// <summary>Subpages added after the user approved were never approved.</summary>
    private static void CheckApproved(WikiPlan? approved, WikiPlan now)
    {
        if (approved is null)
        {
            return;
        }

        var added = now.Subpages.Except(approved.Subpages, StringComparer.Ordinal).ToList();
        if (added.Count > 0)
        {
            throw new AzdoApiException(AzdoErrorKind.Conflict, null, $"New subpages since the approval: {Names(added)}. Nothing changed – call the tool again.");
        }
    }

    private static void CheckSize(string content)
    {
        if (Encoding.UTF8.GetByteCount(content) > MaxPageBytes)
        {
            throw new ToolArgumentException("The page is larger than 18 MB. Nothing changed.");
        }
    }

    private static string Comment(ToolArgs args, string verb) =>
        args.String("comment") is { } c && !string.IsNullOrWhiteSpace(c) ? c : $"{verb} via AzDO MCP";

    private static JsonObject Written(WikiPage page, string message) =>
        new() { ["path"] = page.Path, ["version"] = page.Version, ["url"] = page.Url, ["message"] = message };

    private static string Names(IReadOnlyCollection<string> paths) =>
        string.Join(", ", paths.Take(MaxNamed)) + (paths.Count > MaxNamed ? $" and {paths.Count - MaxNamed} more" : "");

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").Split('\n');

    /// <summary>Lines of <paramref name="a"/> that are not in <paramref name="b"/>, counting repetitions.</summary>
    private static List<string> Without(string[] a, string[] b)
    {
        var rest = b.GroupBy(x => x, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        var result = new List<string>();
        foreach (var line in a)
        {
            if (rest.TryGetValue(line, out var n) && n > 0)
            {
                rest[line] = n - 1;
            }
            else
            {
                result.Add(line);
            }
        }

        return result;
    }

    private static string Excerpt(string text)
    {
        var flat = text.ReplaceLineEndings(" ").Trim();
        return flat.Length <= 120 ? flat : flat[..119] + "…";
    }
}
