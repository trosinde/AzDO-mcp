using System.Text.Json.Nodes;
using AzdoMcp.Core.Azdo;
using static AzdoMcp.Core.Tools.WorkItemReadTools;

namespace AzdoMcp.Core.Tools;

internal static class WorkItemWriteTools
{
    public const long MaxAttachmentBytes = 60L * 1024 * 1024;

    public static IEnumerable<ToolDefinition> All()
    {
        yield return new("create_work_item", ToolGroup.WorkItemsWrite,
            "Creates a work item (Bug, Task, User Story, Feature, Epic or any other type of the project).",
            Schema.Create().Str("type", "Work item type, e.g. Task", required: true).Str("title", "Title", required: true)
                .Str("description", "Description (HTML allowed)").Str("assignedTo", "Assigned to")
                .Str("areaPath", "Area path").Str("iterationPath", "Iteration path").Str("tags", "Tags, separated by ;")
                .Int("parentId", "ID of the parent work item")
                .Obj("fields", "More fields as { \"reference name\": value }").Project().Build(),
            Create);

        yield return new("update_work_item", ToolGroup.WorkItemsWrite,
            "Changes fields of a work item, e.g. state, assignee or priority.",
            Schema.Create().Int("id", "Work item ID", required: true)
                .Obj("fields", "Fields to set as { \"reference name\": value }, e.g. { \"System.State\": \"Resolved\" }")
                .Str("title", "New title").Str("state", "New state").Str("assignedTo", "New assignee").Project().Build(),
            Update);

        yield return new("add_work_item_comment", ToolGroup.WorkItemsWrite,
            "Adds a comment to a work item.",
            Schema.Create().Int("id", "Work item ID", required: true).Str("text", "Comment text (HTML or Markdown)", required: true).Project().Build(),
            AddComment);

        yield return new("update_work_item_comment", ToolGroup.WorkItemsWrite,
            "Changes an existing comment of a work item.",
            Schema.Create().Int("id", "Work item ID", required: true).Int("commentId", "Comment ID", required: true)
                .Str("text", "New comment text", required: true).Project().Build(),
            UpdateComment);

        yield return new("add_work_item_relation", ToolGroup.WorkItemsWrite,
            "Links two work items (parent, child, related, predecessor, successor, duplicate, …).",
            Schema.Create().Int("id", "Work item ID", required: true).Int("targetId", "ID of the target work item", required: true)
                .Str("relationType", "parent, child, related, predecessor, successor, duplicate, duplicate-of, tests, tested-by or reference name", required: true)
                .Str("comment", "Comment on the link").Project().Build(),
            AddRelation);

        yield return new("add_work_item_attachment", ToolGroup.WorkItemsWrite,
            "Attaches a file to a work item (local path or Base64 content, at most 60 MB).",
            Schema.Create().Int("id", "Work item ID", required: true).Str("filePath", "Local file path")
                .Str("fileName", "File name (required with contentBase64)").Str("contentBase64", "File content as Base64")
                .Str("comment", "Comment on the attachment").Project().Build(),
            AddAttachment);
    }

    private static async Task<string> Create(ToolInvocation t)
    {
        var type = t.Args.RequiredString("type");
        var ops = new JsonArray { Op("/fields/System.Title", t.Args.RequiredString("title")) };
        AddIf(ops, "System.Description", t.Args.String("description"));
        AddIf(ops, "System.AssignedTo", t.Args.String("assignedTo"));
        AddIf(ops, "System.AreaPath", t.Args.String("areaPath"));
        AddIf(ops, "System.IterationPath", t.Args.String("iterationPath"));
        AddIf(ops, "System.Tags", t.Args.String("tags"));
        AddFields(ops, t.Args.Object("fields"));
        if (t.Args.Int("parentId") is { } parent)
        {
            ops.Add(RelationOp(t.Azdo, Relations.Resolve("parent"), parent, null));
        }

        var created = await t.Azdo.JsonPatchAsync(HttpMethod.Post,
            $"{t.Azdo.ProjectUrl}/_apis/wit/workitems/${Uri.EscapeDataString(type)}?api-version={AzdoClient.ApiVersion}", ops, t.CancellationToken).ConfigureAwait(false);
        var id = created?["id"]?.GetValue<int>() ?? 0;
        t.WorkItemId = id;
        return Output(new JsonObject { ["id"] = id, ["type"] = type, ["url"] = WebUrl(t.Azdo, id), ["message"] = $"{type} #{id} angelegt." });
    }

    private static async Task<string> Update(ToolInvocation t)
    {
        var id = t.Args.RequiredInt("id");
        t.WorkItemId = id;
        var ops = new JsonArray();
        AddIf(ops, "System.Title", t.Args.String("title"));
        AddIf(ops, "System.State", t.Args.String("state"));
        AddIf(ops, "System.AssignedTo", t.Args.String("assignedTo"));
        AddFields(ops, t.Args.Object("fields"));
        if (ops.Count == 0)
        {
            throw new ToolArgumentException("Nothing to change: give “fields”, “title”, “state” or “assignedTo”.");
        }

        var updated = await t.Azdo.JsonPatchAsync(HttpMethod.Patch,
            $"{t.Azdo.ProjectUrl}/_apis/wit/workitems/{id}?api-version={AzdoClient.ApiVersion}", ops, t.CancellationToken).ConfigureAwait(false);
        return Output(new JsonObject { ["id"] = id, ["rev"] = updated?["rev"]?.DeepClone(), ["url"] = WebUrl(t.Azdo, id), ["message"] = $"#{id} changed." });
    }

    private static async Task<string> AddComment(ToolInvocation t)
    {
        var id = t.Args.RequiredInt("id");
        t.WorkItemId = id;
        var res = await t.Azdo.PostJsonAsync($"{t.Azdo.ProjectUrl}/_apis/wit/workItems/{id}/comments?api-version={AzdoClient.CommentsApiVersion}",
            new { text = t.Args.RequiredString("text") }, t.CancellationToken).ConfigureAwait(false);
        return Output(new JsonObject { ["workItemId"] = id, ["commentId"] = res?["id"]?.DeepClone(), ["url"] = WebUrl(t.Azdo, id) });
    }

    private static async Task<string> UpdateComment(ToolInvocation t)
    {
        var id = t.Args.RequiredInt("id");
        t.WorkItemId = id;
        var commentId = t.Args.RequiredInt("commentId");
        var res = await t.Azdo.PatchJsonAsync($"{t.Azdo.ProjectUrl}/_apis/wit/workItems/{id}/comments/{commentId}?api-version={AzdoClient.CommentsApiVersion}",
            new { text = t.Args.RequiredString("text") }, t.CancellationToken).ConfigureAwait(false);
        return Output(new JsonObject { ["workItemId"] = id, ["commentId"] = res?["id"]?.DeepClone() ?? commentId, ["version"] = res?["version"]?.DeepClone(), ["url"] = WebUrl(t.Azdo, id) });
    }

    private static async Task<string> AddRelation(ToolInvocation t)
    {
        var id = t.Args.RequiredInt("id");
        t.WorkItemId = id;
        var target = t.Args.RequiredInt("targetId");
        var rel = Relations.Resolve(t.Args.RequiredString("relationType"));
        var ops = new JsonArray { RelationOp(t.Azdo, rel, target, t.Args.String("comment")) };
        await t.Azdo.JsonPatchAsync(HttpMethod.Patch, $"{t.Azdo.ProjectUrl}/_apis/wit/workitems/{id}?api-version={AzdoClient.ApiVersion}", ops, t.CancellationToken).ConfigureAwait(false);
        return Output(new JsonObject { ["id"] = id, ["targetId"] = target, ["relation"] = Relations.Friendly(rel), ["url"] = WebUrl(t.Azdo, id) });
    }

    private static async Task<string> AddAttachment(ToolInvocation t)
    {
        var id = t.Args.RequiredInt("id");
        t.WorkItemId = id;
        byte[] content;
        string fileName;
        if (t.Args.String("filePath") is { Length: > 0 } path)
        {
            var info = new FileInfo(path);
            if (!info.Exists)
            {
                throw new ToolArgumentException($"File not found: {path}");
            }

            if (info.Length > MaxAttachmentBytes)
            {
                throw new ToolArgumentException($"File is {info.Length / 1024 / 1024} MB – at most 60 MB allowed.");
            }

            content = await File.ReadAllBytesAsync(path, t.CancellationToken).ConfigureAwait(false);
            fileName = t.Args.String("fileName") ?? info.Name;
        }
        else if (t.Args.String("contentBase64") is { Length: > 0 } b64)
        {
            if ((long)b64.Length * 3 / 4 > MaxAttachmentBytes + 3)
            {
                throw new ToolArgumentException("Content is larger than 60 MB – at most 60 MB allowed.");
            }

            try
            {
                content = Convert.FromBase64String(b64);
            }
            catch (FormatException)
            {
                throw new ToolArgumentException("“contentBase64” is not valid Base64.");
            }

            fileName = t.Args.RequiredString("fileName");
        }
        else
        {
            throw new ToolArgumentException("Give “filePath” or “contentBase64”.");
        }

        var upload = await t.Azdo.PostBytesAsync(
            $"{t.Azdo.ProjectUrl}/_apis/wit/attachments?fileName={Uri.EscapeDataString(fileName)}&api-version={AzdoClient.ApiVersion}", content, t.CancellationToken).ConfigureAwait(false);
        var url = upload?["url"]?.GetValue<string>() ?? throw new AzdoApiException(AzdoErrorKind.Other, null, "Upload returned no URL.");

        var attributes = new JsonObject();
        if (t.Args.String("comment") is { Length: > 0 } c)
        {
            attributes["comment"] = c;
        }

        var ops = new JsonArray
        {
            new JsonObject
            {
                ["op"] = "add",
                ["path"] = "/relations/-",
                ["value"] = new JsonObject { ["rel"] = "AttachedFile", ["url"] = url, ["attributes"] = attributes },
            },
        };
        await t.Azdo.JsonPatchAsync(HttpMethod.Patch, $"{t.Azdo.ProjectUrl}/_apis/wit/workitems/{id}?api-version={AzdoClient.ApiVersion}", ops, t.CancellationToken).ConfigureAwait(false);
        return Output(new JsonObject { ["id"] = id, ["fileName"] = fileName, ["size"] = content.Length, ["url"] = WebUrl(t.Azdo, id) });
    }

    private static JsonObject Op(string path, JsonNode? value) => new() { ["op"] = "add", ["path"] = path, ["value"] = value };

    private static void AddIf(JsonArray ops, string field, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            ops.Add(Op("/fields/" + field, value));
        }
    }

    private static void AddFields(JsonArray ops, JsonObject? fields)
    {
        foreach (var (name, value) in fields ?? [])
        {
            if (string.IsNullOrWhiteSpace(name) || name.Contains('/'))
            {
                throw new ToolArgumentException($"Invalid field name “{name}”.");
            }

            ops.Add(Op("/fields/" + name, value?.DeepClone()));
        }
    }

    private static JsonObject RelationOp(AzdoClient client, string rel, int target, string? comment)
    {
        var value = new JsonObject { ["rel"] = rel, ["url"] = $"{client.CollectionUrl}/_apis/wit/workItems/{target}" };
        if (!string.IsNullOrEmpty(comment))
        {
            value["attributes"] = new JsonObject { ["comment"] = comment };
        }

        return new JsonObject { ["op"] = "add", ["path"] = "/relations/-", ["value"] = value };
    }
}
