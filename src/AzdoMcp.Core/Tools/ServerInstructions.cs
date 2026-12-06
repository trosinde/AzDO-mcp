using AzdoMcp.Core.Connections;

namespace AzdoMcp.Core.Tools;

/// <summary>
/// Instructions sent at MCP initialize: the Short names of all visible projects, so the AI knows from the
/// first message that "SHOP" means an Azure DevOps project. Contains no PAT and no collection URL.
/// </summary>
public static class ServerInstructions
{
    public static string Build(IReadOnlyList<ProjectRef> projects)
    {
        var shown = projects.Where(p => p.Project.Visible).ToList();
        if (shown.Count == 0)
        {
            return "Azure DevOps tools. No project configured yet – in AzDO MCP Manager, add a connection under “Connections & PATs” and discover projects.";
        }

        var lines = new List<string> { "Azure DevOps projects (short name = project name (connection)):" };
        lines.AddRange(shown.Select(p => $"{p.Alias} = {p.Project.Name} ({p.Connection.Name})"));
        if (shown.FirstOrDefault(p => p.Project.IsDefault) is { } standard)
        {
            lines.Add($"Standardprojekt: {standard.Alias}");
        }

        var first = shown[0].Alias;
        lines.Add($"When the user names one of these short names, that Azure DevOps project is meant: call the tools directly with project=\"<short name>\" without asking. Example: “show me work item 4711 from {first}” → get_work_item with project=\"{first}\", id=4711.");
        lines.Add("For metrics and overviews use analyze_pull_requests or analyze_test_results instead of many single queries; trace_links follows links between work items, pull requests, commits, builds and tests.");
        return string.Join("\n", lines);
    }
}
