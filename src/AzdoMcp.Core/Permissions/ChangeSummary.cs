using System.Text.Json.Nodes;
using AzdoMcp.Core.Azdo;
using AzdoMcp.Core.Tools;

namespace AzdoMcp.Core.Permissions;

/// <summary>
/// Builds the German title and summary of an approval request. Values appear only here
/// (shown to the user), never in the audit log.
/// </summary>
public static class ChangeSummary
{
    private const int MaxValue = 60;

    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["System.State"] = "Status",
        ["System.Title"] = "Title",
        ["System.AssignedTo"] = "Assigned to",
        ["System.AreaPath"] = "Area",
        ["System.IterationPath"] = "Iteration",
        ["System.Tags"] = "Tags",
        ["System.Description"] = "Description",
        ["System.Reason"] = "Reason",
        ["Microsoft.VSTS.Common.Priority"] = "Priority",
        ["Microsoft.VSTS.Common.Severity"] = "Severity",
        ["Microsoft.VSTS.Scheduling.RemainingWork"] = "Remaining work",
        ["Microsoft.VSTS.Scheduling.OriginalEstimate"] = "Original estimate",
        ["Microsoft.VSTS.Scheduling.StoryPoints"] = "Story Points",
        ["Microsoft.VSTS.Common.AcceptanceCriteria"] = "Acceptance criteria",
    };

    public static string Label(string field) => Labels.TryGetValue(field, out var l) ? l : field;

    public static string Title(string client, ToolDefinition tool, ToolArgs args, string? connection)
    {
        var where = connection is null ? "" : $" in {connection}";
        var id = args.Has("id") ? SafeInt(args, "id") : null;
        return tool.Name switch
        {
            "create_work_item" => $"{client} wants to create a {args.String("type") ?? "work item"}{where}",
            "create_pull_request" => $"{client} wants to create a pull request{where}",
            "update_pull_request" => $"{client} wants to change pull request {id}{where}",
            "add_pull_request_reviewers" => $"{client} wants to add reviewers to pull request {id}{where}",
            "create_wiki_page" => $"{client} wants to create wiki page {args.String("path")}{where}",
            "update_wiki_page" => $"{client} wants to change wiki page {args.String("path")}{where}",
            "move_wiki_page" => $"{client} wants to move wiki page {args.String("path")}{where}",
            "delete_wiki_page" => $"{client} wants to delete wiki page {args.String("path")}{where}",
            _ when tool.IsWrite && id is not null => $"{client} wants to change #{id}{where}",
            _ => $"{client} wants to run {tool.Name}{where}",
        };
    }

    /// <summary>
    /// Summary line; for update_work_item the current values are read first (read call) to show "old → new".
    /// </summary>
    public static async Task<string> BuildAsync(ToolDefinition tool, ToolArgs args, AzdoClient? client, CancellationToken ct)
    {
        string detail;
        try
        {
            detail = tool.Name switch
            {
                "update_work_item" => await UpdateSummary(args, client, ct).ConfigureAwait(false),
                "create_pull_request" => await PullRequestWriteTools.ApprovalSummaryAsync(args, client, ct).ConfigureAwait(false),
                "update_pull_request" => PullRequestWriteTools.UpdateApprovalSummary(args),
                "add_pull_request_reviewers" => PullRequestWriteTools.ReviewersApprovalSummary(args),
                "create_wiki_page" or "update_wiki_page" or "move_wiki_page" or "delete_wiki_page" => await WikiTools.ApprovalSummaryAsync(tool.Name, args, client, ct).ConfigureAwait(false),
                "create_work_item" => $"Type {args.String("type")}, title “{Short(args.String("title"))}”" + FieldList(args.Object("fields")),
                "add_work_item_comment" => $"Comment: “{Short(args.String("text"))}”",
                "update_work_item_comment" => $"Change comment {args.String("commentId")}: “{Short(args.String("text"))}”",
                "add_work_item_relation" => $"Link {args.String("relationType")} → #{args.String("targetId")}",
                "add_work_item_attachment" => $"Attachment {args.String("fileName") ?? Path.GetFileName(args.String("filePath") ?? "")}",
                _ => GenericSummary(args),
            };
        }
        // Wiki tools check the request first: what cannot work is refused before the user is asked.
        catch (Exception ex) when (tool.Group != ToolGroup.WikiWrite && ex is ToolArgumentException or FormatException or InvalidOperationException)
        {
            detail = GenericSummary(args);
        }

        return $"{tool.Name}: {detail}";
    }

    private static async Task<string> UpdateSummary(ToolArgs args, AzdoClient? client, CancellationToken ct)
    {
        var changes = new List<(string Field, JsonNode? Value)>();
        void Add(string field, string? value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                changes.Add((field, JsonValue.Create(value)));
            }
        }

        Add("System.Title", args.String("title"));
        Add("System.State", args.String("state"));
        Add("System.AssignedTo", args.String("assignedTo"));
        foreach (var (k, v) in args.Object("fields") ?? [])
        {
            changes.Add((k, v));
        }

        if (changes.Count == 0)
        {
            return "no change given";
        }

        JsonNode? current = null;
        if (client is not null && args.Int("id") is { } id)
        {
            try
            {
                var fields = string.Join(',', changes.Select(c => c.Field).Distinct());
                current = (await client.GetAsync($"{client.ProjectUrl}/_apis/wit/workitems/{id}?fields={Uri.EscapeDataString(fields)}&api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false))?["fields"];
            }
            catch (AzdoApiException)
            {
                // Without old values the summary shows only the new ones.
            }
        }

        return string.Join(", ", changes.Select(c =>
        {
            var old = current?[c.Field];
            var newText = Format(c.Value);
            return old is null ? $"{Label(c.Field)} → {newText}" : $"{Label(c.Field)} {Format(old)} → {newText}";
        }));
    }

    private static string FieldList(System.Text.Json.Nodes.JsonObject? fields) =>
        fields is null || fields.Count == 0 ? "" : ", " + string.Join(", ", fields.Select(kv => $"{Label(kv.Key)} = {Format(kv.Value)}"));

    private static string GenericSummary(ToolArgs args) => "Call with the given parameters";

    private static string Format(JsonNode? node) => node switch
    {
        null => "(leer)",
        JsonObject o when o["displayName"] is { } dn => Short(dn.ToString()),
        JsonValue v => Short(v.ToString()),
        _ => Short(node.ToJsonString()),
    };

    private static string Short(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }

        text = text.ReplaceLineEndings(" ");
        return text.Length <= MaxValue ? text : text[..(MaxValue - 1)] + "…";
    }

    private static int? SafeInt(ToolArgs args, string name)
    {
        try
        {
            return args.Int(name);
        }
        catch (ToolArgumentException)
        {
            return null;
        }
    }
}
