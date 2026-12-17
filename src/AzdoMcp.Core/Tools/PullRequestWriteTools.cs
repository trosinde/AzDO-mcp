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
            + "Does not push, merge, vote or add reviewers.",
            Schema.Create()
                .Str("repository", "Name or ID of the repository", required: true)
                .Str("sourceBranch", "Source branch, already pushed, e.g. feature/retry", required: true)
                .Str("targetBranch", "Target branch (default: default branch of the repository)")
                .Str("title", "Title", required: true)
                .Str("description", "Description (Markdown), at most 3994 characters; the AI marking code is put in front")
                .Bool("draft", "Create as draft")
                .IntArray("workItemIds", "IDs of work items to link")
                .Project().Build(),
            Create);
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

        return await SummarizeAsync(c, r, commits, ct).ConfigureAwait(false);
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

        var preview = await PreviewAsync(c, r, target, tip, ct).ConfigureAwait(false);
        var body = new JsonObject
        {
            ["sourceRefName"] = "refs/heads/" + r.Source,
            ["targetRefName"] = "refs/heads/" + target,
            ["title"] = r.Title,
            ["description"] = AiMarking.Description(r.Description, preview),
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
            marking = await SummarizeAsync(c, r, (prCommits?["value"] as JsonArray ?? []).OfType<JsonObject>().ToList(), ct).ConfigureAwait(false);
            if (!marking.SameAs(preview))
            {
                await c.PatchJsonAsync($"{c.ProjectUrl}/_apis/git/repositories/{r.Repo}/pullrequests/{id}?api-version={AzdoClient.ApiVersion}",
                    new JsonObject { ["description"] = AiMarking.Description(r.Description, marking) }, ct).ConfigureAwait(false);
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
    private static async Task<AiMarkingSummary> SummarizeAsync(AzdoClient c, Request r, List<JsonObject> commits, CancellationToken ct)
    {
        var result = new List<CommitMarking>();
        foreach (var commit in commits.Take(MaxCommits))
        {
            var id = Shape.Str(commit["commitId"]) ?? "";
            var message = Shape.Str(commit["comment"]);
            if (commit["commentTruncated"] is JsonValue v && v.GetValueKind() == System.Text.Json.JsonValueKind.True && id.Length > 0)
            {
                var full = await c.GetAsync($"{c.ProjectUrl}/_apis/git/repositories/{r.Repo}/commits/{Uri.EscapeDataString(id)}?api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false);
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
