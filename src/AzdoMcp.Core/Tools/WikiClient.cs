using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AzdoMcp.Core.Azdo;

namespace AzdoMcp.Core.Tools;

internal sealed record WikiPage(string Path, int? Id, int? Order, string Content, string? Version, string? Url);

internal sealed record WikiNode(string Path, int? Id, bool IsParent);

/// <summary>Links that no longer fit after a move, by page (path after the move).</summary>
internal sealed record WikiLinkReport(IReadOnlyList<(string Page, IReadOnlyList<string> Links)> Pages, bool Complete);

/// <summary>Page paths: "/A/B", titles as shown in the wiki.</summary>
internal static class WikiPath
{
    public const int MaxLength = 235;

    public static string Parse(string text, bool writing = false)
    {
        var path = "/" + text.Trim().Trim('/');
        if (path == "/")
        {
            return writing ? throw new ToolArgumentException("Give a page path, e.g. /Guides/Setup – the root of the wiki cannot be changed.") : path;
        }

        CheckLength(path);
        foreach (var title in path[1..].Split('/'))
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ToolArgumentException($"Path “{path}” has an empty part.");
            }

            if (writing && (title.Any(c => c is '\\' or '#' || char.IsControl(c) || char.IsSurrogate(c)) || title[0] == '.' || title[^1] == '.'))
            {
                throw new ToolArgumentException($"Title “{title}” is not allowed: no \\ or #, no control characters or emojis, no period at the start or end.");
            }
        }

        return path;
    }

    public static void CheckLength(string path)
    {
        if (path.Length > MaxLength)
        {
            throw new ToolArgumentException($"Path too long: {path.Length} characters, at most {MaxLength} (“{path[..60]}…”).");
        }
    }

    public static string Parent(string path)
    {
        var slash = path.LastIndexOf('/');
        return slash > 0 ? path[..slash] : "/";
    }

    public static bool IsBelow(string path, string parent) => path.StartsWith(parent + "/", StringComparison.Ordinal);

    /// <summary>Path after moving <paramref name="from"/> to <paramref name="to"/>; other paths stay.</summary>
    public static string Map(string path, string from, string to) =>
        path == from || IsBelow(path, from) ? to + path[from.Length..] : path;
}

/// <summary>REST calls for the pages of the project wiki of one project.</summary>
internal sealed class WikiClient
{
    private readonly AzdoClient _client;
    private readonly string _base;

    private WikiClient(AzdoClient client, string wikiId)
    {
        _client = client;
        _base = $"{client.ProjectUrl}/_apis/wiki/wikis/{Uri.EscapeDataString(wikiId)}";
    }

    /// <summary>Finds the project wiki; code wikis are never used.</summary>
    public static async Task<WikiClient> OpenAsync(AzdoClient client, CancellationToken ct)
    {
        var list = await client.GetAsync($"{client.ProjectUrl}/_apis/wiki/wikis?api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false);
        var ids = (list?["value"] as JsonArray ?? [])
            .Where(w => string.Equals(Shape.Str(w?["type"]), "projectWiki", StringComparison.OrdinalIgnoreCase))
            .Select(w => Shape.Str(w?["id"])).OfType<string>().ToList();
        return ids.Count switch
        {
            1 => new WikiClient(client, ids[0]),
            0 => throw new ToolArgumentException($"Project {client.ProjectName} has no project wiki. Create it in Azure DevOps under Overview > Wiki; code wikis are edited through Git."),
            _ => throw new ToolArgumentException($"Project {client.ProjectName} has {ids.Count} project wikis – not clear which one is meant."),
        };
    }

    /// <summary>The page with content and version, or null when it does not exist.</summary>
    public async Task<WikiPage?> PageAsync(string path, CancellationToken ct)
    {
        try
        {
            var (body, version) = await _client.SendVersionedAsync(HttpMethod.Get, Url("pages", path, "includeContent=true"), null, null, ct).ConfigureAwait(false);
            return new WikiPage(Shape.Str(body?["path"]) ?? path, Shape.Int(body?["id"]), Shape.Int(body?["order"]), Shape.Str(body?["content"]) ?? "", version, Shape.Str(body?["remoteUrl"]));
        }
        catch (AzdoApiException ex) when (ex.StatusCode == 404)
        {
            return null;
        }
    }

    public async Task<WikiPage> RequirePageAsync(string path, CancellationToken ct) =>
        await PageAsync(path, ct).ConfigureAwait(false) ?? throw await MissingAsync(path, ct).ConfigureAwait(false);

    /// <summary>"Does not exist", naming a page that differs only in upper and lower case.</summary>
    public async Task<ToolArgumentException> MissingAsync(string path, CancellationToken ct)
    {
        var siblings = await TreeAsync(WikiPath.Parent(path), false, ct).ConfigureAwait(false) ?? [];
        var similar = siblings.FirstOrDefault(s => string.Equals(s.Path, path, StringComparison.OrdinalIgnoreCase));
        return new ToolArgumentException($"Page “{path}” does not exist." + (similar is null ? "" : $" Did you mean “{similar.Path}”?"));
    }

    /// <summary>All pages below a path without the page itself, or null when it does not exist.</summary>
    public async Task<IReadOnlyList<WikiNode>?> TreeAsync(string path, bool recursive, CancellationToken ct)
    {
        JsonNode? root;
        try
        {
            root = await _client.GetAsync(Url("pages", path, "recursionLevel=" + (recursive ? "full" : "oneLevel")), ct).ConfigureAwait(false);
        }
        catch (AzdoApiException ex) when (ex.StatusCode == 404)
        {
            return null;
        }

        var nodes = new List<WikiNode>();
        var open = new Stack<JsonNode?>((root?["subPages"] as JsonArray ?? []).Reverse());
        while (open.TryPop(out var n))
        {
            if (Shape.Str(n?["path"]) is not { } p)
            {
                continue;
            }

            var below = n!["subPages"] as JsonArray ?? [];
            nodes.Add(new WikiNode(p, Shape.Int(n["id"]), below.Count > 0 || Shape.Str(n["isParentPage"]) == "true"));
            foreach (var child in below.Reverse())
            {
                open.Push(child);
            }
        }

        return nodes;
    }

    public async Task<IReadOnlyList<string>> SubpagesAsync(string path, CancellationToken ct) =>
        (await TreeAsync(path, true, ct).ConfigureAwait(false) ?? []).Select(n => n.Path).ToList();

    /// <summary>Without a version Azure DevOps creates the page, with it the existing page is changed.</summary>
    public Task PutAsync(string path, string content, string? version, string comment, CancellationToken ct) =>
        _client.SendVersionedAsync(HttpMethod.Put, Url("pages", path, "comment=" + Uri.EscapeDataString(comment)), new JsonObject { ["content"] = content }, version, ct);

    /// <summary>If-Match is not documented for DELETE; the caller compares the version right before.</summary>
    public Task DeleteAsync(string path, string version, string comment, CancellationToken ct) =>
        _client.SendVersionedAsync(HttpMethod.Delete, Url("pages", path, "comment=" + Uri.EscapeDataString(comment)), null, version, ct);

    public Task MoveAsync(string path, string newPath, int? newOrder, string version, string comment, CancellationToken ct)
    {
        var body = new JsonObject { ["path"] = path, ["newPath"] = newPath };
        if (newOrder is { } order)
        {
            body["newOrder"] = order;
        }

        return _client.SendVersionedAsync(HttpMethod.Post, $"{_base}/pagemoves?comment={Uri.EscapeDataString(comment)}&api-version={AzdoClient.ApiVersion}", body, version, ct);
    }

    private string Url(string resource, string path, string query) =>
        $"{_base}/{resource}?path={Uri.EscapeDataString(path)}&{query}&api-version={AzdoClient.ApiVersion}";
}

/// <summary>Finds links between wiki pages that break when a page moves.</summary>
internal static partial class WikiLinks
{
    /// <summary>Pages searched for links; larger wikis are reported as not completely checked.</summary>
    public const int MaxPages = 200;

    /// <summary>Target of a Markdown link; blanks are allowed inside &lt;…&gt;.</summary>
    [GeneratedRegex(@"\]\(\s*(?:<([^>\n]+)>|([^)\s]+))")]
    private static partial Regex LinkTarget();

    public static async Task<WikiLinkReport> FindAsync(WikiClient wiki, string from, string to, CancellationToken ct)
    {
        var all = await wiki.SubpagesAsync("/", ct).ConfigureAwait(false);
        var found = new ConcurrentBag<(string Page, IReadOnlyList<string> Links)>();
        var unread = 0;
        await Expand.ForEachAsync(all.Take(MaxPages), async (path, token) =>
        {
            try
            {
                if (await wiki.PageAsync(path, token).ConfigureAwait(false) is { } page && Broken(page.Content, path, from, to) is { Count: > 0 } links)
                {
                    found.Add((WikiPath.Map(path, from, to), links));
                }
            }
            catch (AzdoApiException)
            {
                Interlocked.Increment(ref unread);
            }
        }, ct).ConfigureAwait(false);
        return new WikiLinkReport(found.OrderBy(x => x.Page, StringComparer.Ordinal).ToList(), all.Count <= MaxPages && unread == 0);
    }

    /// <summary>Links on <paramref name="page"/> that point elsewhere than before once <paramref name="from"/> is <paramref name="to"/>.</summary>
    internal static IReadOnlyList<string> Broken(string content, string page, string from, string to)
    {
        var (oldRoot, newRoot) = (Normal(from), Normal(to));
        var before = WikiPath.Parent(Normal(page));
        var after = WikiPath.Parent(WikiPath.Map(Normal(page), oldRoot, newRoot));
        return LinkTarget().Matches(content)
            .Select(m => m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value)
            .Distinct(StringComparer.Ordinal)
            .Where(link => Resolve(link, before) is { } target && Resolve(link, after) != WikiPath.Map(target, oldRoot, newRoot))
            .ToList();
    }

    /// <summary>Normalised page path of a link seen from a folder, or null when it is no link to a wiki page.</summary>
    private static string? Resolve(string link, string folder)
    {
        var target = link;
        var pagePath = target.IndexOf("pagePath=", StringComparison.OrdinalIgnoreCase);
        if (pagePath >= 0)
        {
            target = target[(pagePath + "pagePath=".Length)..].Split('&', '#')[0];
        }
        else if (target.Contains(':', StringComparison.Ordinal) || target.StartsWith("//", StringComparison.Ordinal))
        {
            return null; // web address, mail or other scheme
        }
        else
        {
            target = target.Split('#', '?')[0];
        }

        if (target.Length == 0)
        {
            return null;
        }

        target = Normal(Uri.UnescapeDataString(target));
        var parts = new List<string>(target.StartsWith('/') ? [] : folder.Split('/', StringSplitOptions.RemoveEmptyEntries));
        foreach (var part in target.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == "..")
            {
                if (parts.Count > 0)
                {
                    parts.RemoveAt(parts.Count - 1);
                }
            }
            else if (part != ".")
            {
                parts.Add(part);
            }
        }

        return "/" + string.Join('/', parts);
    }

    /// <summary>Links may write blanks as hyphens and end in .md; case is ignored so that nothing is missed.</summary>
    private static string Normal(string path)
    {
        var p = path.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ? path[..^3] : path;
        return p.Replace('-', ' ').ToUpperInvariant();
    }
}
