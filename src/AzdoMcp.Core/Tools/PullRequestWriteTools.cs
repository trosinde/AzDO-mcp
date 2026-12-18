using System.Text.Json.Nodes;
using AzdoMcp.Core.Azdo;
using static AzdoMcp.Core.Tools.WorkItemReadTools;

namespace AzdoMcp.Core.Tools;

/// <summary>Group "Write pull requests": opens pull requests and marks them with the AI marking of their commits.</summary>
internal static class PullRequestWriteTools
{
    /// <summary>Commits read per pull request; more are reported as truncated.</summary>
    public const int MaxCommits = 100;

    /// <summary>Longest description Azdo accepts for a pull request.</summary>
    public const int MaxDescription = 4000;

    public const string LabelsApiVersion = "6.0-preview.1";

    public static IEnumerable<ToolDefinition> All()
    {
        yield return new("create_pull_request", ToolGroup.PullRequestsWrite,
            "Creates a pull request from a pushed source branch into a target branch (default: the repository's default branch). "
            + "Reads the AI marking trailers (AI-Usage, AI-Tool, AI-Model) of its commits, sets the label AI-Generated or AI-Assisted "
            + "and puts a 5-character AI marking code (§ + counts of generated, assisted, none and unmarked commits) on the first line of the description. "
            + "A description longer than 3994 characters is an error, nothing is shortened. If an active pull request for the same branches exists, returns it. "
            + "Does not push, merge or vote; reviewers are added with add_pull_request_reviewers.",
            Schema.Create()
                .Str("repository", "Name or ID of the repository", required: true)
                .Str("sourceBranch", "Source branch, already pushed, e.g. feature/retry", required: true)
                .Str("targetBranch", "Target branch (default: default branch of the repository)")
                .Str("title", "Title", required: true)
                .Str("description", "Description (Markdown), at most 3994 characters; the AI marking code is put in front. Mention people with @{account} (account name, e.g. @{muster-1}) – they are notified")
                .Bool("draft", "Create as draft")
                .IntArray("workItemIds", "IDs of work items to link")
                .Project().Build(),
            Create);
        yield return new("update_pull_request", ToolGroup.PullRequestsWrite,
            "Changes the title and/or overwrites the description of an existing pull request. "
            + "Reads the AI marking of its current commits again, puts the 5-character AI marking code on the first line of the description "
            + "and makes sure the label AI-Generated or AI-Assisted is set (and the other one removed). "
            + "A description longer than 3994 characters is an error, nothing is shortened or changed. Without \"description\" the existing text is kept.",
            Schema.Create()
                .Int("id", "ID of the pull request", required: true)
                .Str("title", "New title")
                .Str("description", "New description (Markdown), replaces the old one, at most 3994 characters; the AI marking code is put in front. Mention people with @{account} (account name, e.g. @{muster-1}) – they are notified")
                .Project().Build(),
            Update);
        yield return new("add_pull_request_reviewers", ToolGroup.PullRequestsWrite,
            "Adds reviewers to an existing pull request, by account name (e.g. muster-1 or EXAMPLE\\muster-1; display names and mail addresses are not accepted). "
            + "Each account must match exactly one active person; otherwise nothing is added and similar accounts are listed. Reviewers already on the pull request keep their vote; "
            + "with required=true they become required reviewers.",
            Schema.Create()
                .Int("id", "ID of the pull request", required: true)
                .StrArray("reviewers", "Account names, e.g. [\"muster-1\", \"EXAMPLE\\\\muster-2\"]")
                .Bool("required", "Add as required reviewers (default false)")
                .Project().Build(),
            AddReviewers);
    }

    /// <summary>Text for the approval window of add_pull_request_reviewers.</summary>
    internal static string ReviewersApprovalSummary(ToolArgs args) =>
        $"pull request {args.Int("id")}: add {(args.Bool("required") ? "required " : "")}reviewers {string.Join(", ", args.StringList("reviewers"))}";

    private static async Task<string> AddReviewers(ToolInvocation t)
    {
        var c = t.Azdo;
        var ct = t.CancellationToken;
        var id = t.Args.RequiredInt("id");
        var names = t.Args.StringList("reviewers").Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (names.Count == 0)
        {
            throw new ToolArgumentException("Parameter “reviewers” is missing – give at least one account name.");
        }

        if (names.Count > 20)
        {
            throw new ToolArgumentException("At most 20 reviewers per call.");
        }

        var required = t.Args.Bool("required");
        var (_, repoId) = await PullRequestAsync(c, id, t.ProjectAlias, ct).ConfigureAwait(false);

        // Resolve everyone first: one unknown name adds nobody.
        var people = new List<Identity>();
        foreach (var name in names)
        {
            people.Add(await Identities.ResolveAsync(c, name, ct).ConfigureAwait(false));
        }

        var added = new JsonArray();
        foreach (var p in people.DistinctBy(x => x.Id))
        {
            await c.PutJsonAsync(
                $"{c.ProjectUrl}/_apis/git/repositories/{Uri.EscapeDataString(repoId)}/pullRequests/{id}/reviewers/{Uri.EscapeDataString(p.Id)}?api-version={AzdoClient.ApiVersion}",
                new JsonObject { ["id"] = p.Id, ["isRequired"] = required }, ct).ConfigureAwait(false);
            added.Add(new JsonObject { ["name"] = p.DisplayName, ["account"] = p.FullAccount, ["required"] = required });
        }

        return Output(new JsonObject { ["id"] = id, ["reviewersAdded"] = added });
    }

    /// <summary>The pull request by ID within the project, or an error naming the project.</summary>
    private static async Task<(JsonNode Pr, string RepoId)> PullRequestAsync(AzdoClient c, int id, string? projectAlias, CancellationToken ct)
    {
        JsonNode? pr;
        try
        {
            pr = await c.GetAsync($"{c.ProjectUrl}/_apis/git/pullrequests/{id}?api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false);
        }
        catch (AzdoApiException ex) when (ex.Kind is AzdoErrorKind.NotFound or AzdoErrorKind.NotAvailable)
        {
            throw new ToolArgumentException($"Pull request {id} does not exist in {projectAlias}.");
        }

        var projectName = Shape.Str(pr?["repository"]?["project"]?["name"]);
        var repoId = Shape.Str(pr?["repository"]?["id"]);
        if (pr is null || repoId is null || (projectName is not null && !string.Equals(projectName, c.ProjectName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ToolArgumentException($"Pull request {id} does not exist in {projectAlias}.");
        }

        return (pr, repoId);
    }

    /// <summary>Text for the approval window of update_pull_request.</summary>
    internal static string UpdateApprovalSummary(ToolArgs args)
    {
        var parts = new List<string> { $"pull request {args.Int("id")}" };
        if (args.String("title") is { } title)
        {
            parts.Add($"title “{Short(title)}”");
        }

        if (args.String("description") is { } d)
        {
            parts.Add($"new description ({d.Length} characters)");
        }

        return string.Join(", ", parts) + " · AI marking: read again from the commits";
    }

    private static async Task<string> Update(ToolInvocation t)
    {
        var c = t.Azdo;
        var ct = t.CancellationToken;
        var id = t.Args.RequiredInt("id");
        var title = t.Args.String("title");
        var description = t.Args.String("description");
        if (title is not null && string.IsNullOrWhiteSpace(title))
        {
            throw new ToolArgumentException("The title must not be empty.");
        }

        AiMarking.CheckLength(description);

        var (pr, repoId) = await PullRequestAsync(c, id, t.ProjectAlias, ct).ConfigureAwait(false);
        var repo = Uri.EscapeDataString(repoId);
        var prBase = $"{c.ProjectUrl}/_apis/git/repositories/{repo}/pullRequests/{id}";
        var commits = await c.GetAsync($"{prBase}/commits?$top={MaxCommits + 1}&api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false);
        var marking = await SummarizeAsync(c, repo, (commits?["value"] as JsonArray ?? []).OfType<JsonObject>().ToList(), ct).ConfigureAwait(false);

        string? expanded = null;
        IReadOnlyList<Identity> mentioned = [];
        if (description is not null)
        {
            (expanded, mentioned) = await Mentions.ExpandAsync(c, description, ct).ConfigureAwait(false);
        }

        var body = new JsonObject { ["description"] = AiMarking.Description(expanded ?? Shape.Str(pr["description"]), marking) };
        if (title is not null)
        {
            body["title"] = title;
        }

        await c.PatchJsonAsync($"{c.ProjectUrl}/_apis/git/repositories/{repo}/pullrequests/{id}?api-version={AzdoClient.ApiVersion}", body, ct).ConfigureAwait(false);

        var notes = new JsonArray();
        var labels = (pr["labels"] as JsonArray ?? []).Select(l => Shape.Str(l?["name"])).OfType<string>().ToList();
        try
        {
            // The PR object does not reliably carry its labels; the labels request does.
            var current = await c.GetAsync($"{prBase}/labels?api-version={LabelsApiVersion}", ct).ConfigureAwait(false);
            labels = (current?["value"] as JsonArray ?? []).Select(l => Shape.Str(l?["name"])).OfType<string>().ToList();
        }
        catch (AzdoApiException ex)
        {
            notes.Add($"Labels not readable ({ex.ShortResult}).");
        }

        var wanted = marking.Label;
        var labelSet = wanted is not null && labels.Contains(wanted, StringComparer.OrdinalIgnoreCase);
        if (wanted is not null && !labelSet)
        {
            try
            {
                await c.PostJsonAsync($"{prBase}/labels?api-version={LabelsApiVersion}", new JsonObject { ["name"] = wanted }, ct).ConfigureAwait(false);
                labelSet = true;
            }
            catch (AzdoApiException ex)
            {
                notes.Add($"Label “{wanted}” could not be set ({ex.ShortResult}).");
            }
        }

        foreach (var stale in labels.Where(l => (l is "AI-Generated" or "AI-Assisted") && !string.Equals(l, wanted, StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                await c.SendAsync(HttpMethod.Delete, $"{prBase}/labels/{Uri.EscapeDataString(stale)}?api-version={LabelsApiVersion}", null, ct).ConfigureAwait(false);
                notes.Add($"Label “{stale}” removed.");
            }
            catch (AzdoApiException ex)
            {
                notes.Add($"Label “{stale}” could not be removed ({ex.ShortResult}).");
            }
        }

        if (marking.Unmarked > 0)
        {
            notes.Add($"{marking.UnmarkedText}: " + string.Join(", ", marking.Commits.Where(x => x.Usage is null).Select(x => x.CommitId[..Math.Min(8, x.CommitId.Length)])));
        }

        var result = new JsonObject
        {
            ["id"] = id,
            ["url"] = WebUrl(c, pr as JsonObject, repoId),
            ["titleChanged"] = title is not null,
            ["descriptionChanged"] = description is not null,
            ["mentioned"] = new JsonArray(mentioned.Select(i => (JsonNode)i.ToString()).ToArray()),
            ["aiMarking"] = new JsonObject
            {
                ["code"] = AiMarking.Code(marking),
                ["level"] = marking.LevelText,
                ["label"] = wanted,
                ["labelSet"] = labelSet,
                ["commits"] = marking.Commits.Count,
                ["generated"] = marking.Count(AiUsage.Generated),
                ["assisted"] = marking.Count(AiUsage.Assisted),
                ["none"] = marking.Count(AiUsage.None),
                ["withoutMarking"] = marking.Unmarked,
                ["tools"] = new JsonArray(marking.Tools.Select(x => (JsonNode)x).ToArray()),
                ["models"] = new JsonArray(marking.Models.Select(x => (JsonNode)x).ToArray()),
            },
        };
        if (notes.Count > 0)
        {
            result["notes"] = notes;
        }

        return Output(result);
    }

    internal sealed record Request(string Repository, string Source, string? Target, string Title, string? Description, bool Draft, IReadOnlyList<int> WorkItems)
    {
        public static Request From(ToolArgs a) => new(
            a.RequiredString("repository").Trim(),
            Shape.Branch(a.RequiredString("sourceBranch").Trim())!,
            a.String("targetBranch") is { Length: > 0 } t ? Shape.Branch(t.Trim()) : null,
            a.RequiredString("title"),
            a.String("description"),
            a.Bool("draft"),
            a.IntList("workItemIds"));

        public string Repo => Uri.EscapeDataString(Repository);
    }

    /// <summary>Target branch and the tip of the source branch; the source branch must exist.</summary>
    internal static async Task<(string Target, string SourceTip)> BranchesAsync(AzdoClient c, Request r, CancellationToken ct)
    {
        var refs = await c.GetAsync(
            $"{c.ProjectUrl}/_apis/git/repositories/{r.Repo}/refs?filter={Uri.EscapeDataString("heads/" + r.Source)}&api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false);
        var tip = (refs?["value"] as JsonArray ?? [])
            .FirstOrDefault(x => string.Equals(Shape.Str(x?["name"]), "refs/heads/" + r.Source, StringComparison.Ordinal))?["objectId"];
        if (Shape.Str(tip) is not { Length: > 0 } sourceTip)
        {
            throw new ToolArgumentException($"Branch “{r.Source}” not found in {r.Repository} – push it first.");
        }

        var target = r.Target;
        if (target is null)
        {
            var repo = await c.GetAsync($"{c.ProjectUrl}/_apis/git/repositories/{r.Repo}?api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false);
            target = Shape.Branch(Shape.Str(repo?["defaultBranch"]))
                ?? throw new ToolArgumentException($"Repository {r.Repository} has no default branch – give “targetBranch”.");
        }

        if (string.Equals(target, r.Source, StringComparison.Ordinal))
        {
            throw new ToolArgumentException($"Source and target branch are the same ({target}).");
        }

        return (target, sourceTip);
    }

    /// <summary>
    /// AI marking of the commits in the source branch that are not in the target branch, before the pull request exists.
    /// The direction of itemVersion/compareVersion is not documented: the result must contain the source tip, otherwise
    /// the query is repeated with the versions swapped.
    /// </summary>
    internal static async Task<AiMarkingSummary> PreviewAsync(AzdoClient c, Request r, string target, string sourceTip, CancellationToken ct)
    {
        var commits = await RangeAsync(c, r, r.Source, target, ct).ConfigureAwait(false);
        if (!commits.Any(x => Shape.Str(x["commitId"]) == sourceTip))
        {
            List<JsonObject> swapped;
            try
            {
                swapped = await RangeAsync(c, r, target, r.Source, ct).ConfigureAwait(false);
            }
            catch (AzdoApiException)
            {
                swapped = [];
            }

            commits = swapped.Any(x => Shape.Str(x["commitId"]) == sourceTip) ? swapped : [];
        }

        return await SummarizeAsync(c, r.Repo, commits, ct).ConfigureAwait(false);
    }

    /// <summary>Text for the approval window (D7); never throws for Azure DevOps errors.</summary>
    internal static async Task<string> ApprovalSummaryAsync(ToolArgs args, AzdoClient? client, CancellationToken ct)
    {
        var r = Request.From(args);
        var target = r.Target ?? "default branch";
        string marking;
        if (client is null)
        {
            marking = "not determined";
        }
        else
        {
            try
            {
                var (resolved, tip) = await BranchesAsync(client, r, ct).ConfigureAwait(false);
                target = resolved;
                marking = AiMarking.PreviewText(await PreviewAsync(client, r, resolved, tip, ct).ConfigureAwait(false));
            }
            catch (Exception ex) when (ex is AzdoApiException or ToolArgumentException)
            {
                marking = $"not determined ({ex.Message.TrimEnd('.')})";
            }
        }

        var parts = new List<string> { $"repository {r.Repository}: {r.Source} → {target}", $"title “{Short(r.Title)}”" };
        if (r.Draft)
        {
            parts.Add("draft");
        }

        if (r.WorkItems.Count > 0)
        {
            parts.Add("work items " + string.Join(", ", r.WorkItems.Select(i => "#" + i)));
        }

        return $"{string.Join(", ", parts)} · AI marking: {marking}";
    }

    private static async Task<string> Create(ToolInvocation t)
    {
        var c = t.Azdo;
        var ct = t.CancellationToken;
        var r = Request.From(t.Args);
        AiMarking.CheckLength(r.Description);
        var (target, tip) = await BranchesAsync(c, r, ct).ConfigureAwait(false);

        var existing = await c.GetAsync(
            $"{c.ProjectUrl}/_apis/git/repositories/{r.Repo}/pullrequests?searchCriteria.sourceRefName={Uri.EscapeDataString("refs/heads/" + r.Source)}"
            + $"&searchCriteria.targetRefName={Uri.EscapeDataString("refs/heads/" + target)}&searchCriteria.status=active&api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false);
        if ((existing?["value"] as JsonArray)?.FirstOrDefault() is JsonObject open)
        {
            return Output(new JsonObject
            {
                ["id"] = Shape.Int(open["pullRequestId"]),
                ["url"] = WebUrl(c, open, r.Repository),
                ["existing"] = true,
                ["sourceBranch"] = r.Source,
                ["targetBranch"] = target,
                ["message"] = "An active pull request for these branches exists already – nothing was created.",
            });
        }

        var (description, mentioned) = await Mentions.ExpandAsync(c, r.Description, ct).ConfigureAwait(false);
        var preview = await PreviewAsync(c, r, target, tip, ct).ConfigureAwait(false);
        var body = new JsonObject
        {
            ["sourceRefName"] = "refs/heads/" + r.Source,
            ["targetRefName"] = "refs/heads/" + target,
            ["title"] = r.Title,
            ["description"] = AiMarking.Description(description, preview),
            ["isDraft"] = r.Draft,
        };
        if (r.WorkItems.Count > 0)
        {
            body["workItemRefs"] = new JsonArray(r.WorkItems.Select(i => (JsonNode)new JsonObject { ["id"] = i.ToString(System.Globalization.CultureInfo.InvariantCulture) }).ToArray());
        }

        var created = await c.PostJsonAsync($"{c.ProjectUrl}/_apis/git/repositories/{r.Repo}/pullrequests?api-version={AzdoClient.ApiVersion}", body, ct).ConfigureAwait(false);
        var id = Shape.Int(created?["pullRequestId"]) ?? throw new AzdoApiException(AzdoErrorKind.Other, null, "Azure DevOps returned no pull request ID.");
        var notes = new JsonArray();

        // The pull request's own commit list is exact; the preview only approximates it.
        var marking = preview;
        try
        {
            var prCommits = await c.GetAsync($"{c.ProjectUrl}/_apis/git/repositories/{r.Repo}/pullRequests/{id}/commits?$top={MaxCommits + 1}&api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false);
            marking = await SummarizeAsync(c, r.Repo, (prCommits?["value"] as JsonArray ?? []).OfType<JsonObject>().ToList(), ct).ConfigureAwait(false);
            if (!marking.SameAs(preview))
            {
                await c.PatchJsonAsync($"{c.ProjectUrl}/_apis/git/repositories/{r.Repo}/pullrequests/{id}?api-version={AzdoClient.ApiVersion}",
                    new JsonObject { ["description"] = AiMarking.Description(description, marking) }, ct).ConfigureAwait(false);
                notes.Add("The commits of the pull request differ from the preview in the approval window; the AI marking was updated.");
            }
        }
        catch (AzdoApiException ex)
        {
            notes.Add($"Commits of the pull request not readable ({ex.ShortResult}) – AI marking from the preview.");
        }

        var labelSet = false;
        if (marking.Label is { } label)
        {
            try
            {
                await c.PostJsonAsync($"{c.ProjectUrl}/_apis/git/repositories/{r.Repo}/pullRequests/{id}/labels?api-version={LabelsApiVersion}",
                    new JsonObject { ["name"] = label }, ct).ConfigureAwait(false);
                labelSet = true;
            }
            catch (AzdoApiException ex)
            {
                notes.Add($"Label “{label}” could not be set ({ex.ShortResult}).");
            }
        }

        if (marking.Unmarked > 0)
        {
            notes.Add($"{marking.UnmarkedText}: " + string.Join(", ", marking.Commits.Where(x => x.Usage is null).Select(x => x.CommitId[..Math.Min(8, x.CommitId.Length)])));
        }

        if (marking.Truncated)
        {
            notes.Add($"Only the newest {MaxCommits} commits were checked.");
        }

        var result = new JsonObject
        {
            ["id"] = id,
            ["url"] = WebUrl(c, created as JsonObject, r.Repository),
            ["existing"] = false,
            ["sourceBranch"] = r.Source,
            ["targetBranch"] = target,
            ["isDraft"] = r.Draft,
            ["mentioned"] = new JsonArray(mentioned.Select(i => (JsonNode)i.ToString()).ToArray()),
            ["aiMarking"] = new JsonObject
            {
                ["level"] = marking.LevelText,
                ["label"] = marking.Label,
                ["labelSet"] = labelSet,
                ["commits"] = marking.Commits.Count,
                ["generated"] = marking.Count(AiUsage.Generated),
                ["assisted"] = marking.Count(AiUsage.Assisted),
                ["none"] = marking.Count(AiUsage.None),
                ["withoutMarking"] = marking.Unmarked,
                ["tools"] = new JsonArray(marking.Tools.Select(x => (JsonNode)x).ToArray()),
                ["models"] = new JsonArray(marking.Models.Select(x => (JsonNode)x).ToArray()),
            },
        };
        if (notes.Count > 0)
        {
            result["notes"] = notes;
        }

        return Output(result);
    }

    private static async Task<List<JsonObject>> RangeAsync(AzdoClient c, Request r, string item, string compare, CancellationToken ct)
    {
        var url = $"{c.ProjectUrl}/_apis/git/repositories/{r.Repo}/commits"
            + $"?searchCriteria.itemVersion.version={Uri.EscapeDataString(item)}&searchCriteria.itemVersion.versionType=branch"
            + $"&searchCriteria.compareVersion.version={Uri.EscapeDataString(compare)}&searchCriteria.compareVersion.versionType=branch"
            + $"&searchCriteria.$top={MaxCommits + 1}&api-version={AzdoClient.ApiVersion}";
        var res = await c.GetAsync(url, ct).ConfigureAwait(false);
        return (res?["value"] as JsonArray ?? []).OfType<JsonObject>().ToList();
    }

    /// <summary>Parses the trailers of up to <see cref="MaxCommits"/> commits; truncated messages are read in full first.</summary>
    private static async Task<AiMarkingSummary> SummarizeAsync(AzdoClient c, string repo, List<JsonObject> commits, CancellationToken ct)
    {
        var result = new List<CommitMarking>();
        foreach (var commit in commits.Take(MaxCommits))
        {
            var id = Shape.Str(commit["commitId"]) ?? "";
            var message = Shape.Str(commit["comment"]);
            if (commit["commentTruncated"] is JsonValue v && v.GetValueKind() == System.Text.Json.JsonValueKind.True && id.Length > 0)
            {
                var full = await c.GetAsync($"{c.ProjectUrl}/_apis/git/repositories/{repo}/commits/{Uri.EscapeDataString(id)}?api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false);
                message = Shape.Str(full?["comment"]) ?? message;
            }

            result.Add(AiMarking.Parse(id, message));
        }

        return new AiMarkingSummary(result, commits.Count > MaxCommits);
    }

    private static string WebUrl(AzdoClient c, JsonObject? pr, string repository)
    {
        var name = Shape.Str(pr?["repository"]?["name"]) ?? repository;
        return $"{c.ProjectUrl}/_git/{Uri.EscapeDataString(name)}/pullrequest/{Shape.Int(pr?["pullRequestId"])}";
    }

    private static string Short(string text, int max = 60)
    {
        text = text.ReplaceLineEndings(" ");
        return text.Length <= max ? text : text[..(max - 1)] + "…";
    }
}
