namespace AzdoMcp.Core;

/// <summary>Tool groups as shown on the "Tools &amp; permissions" page.</summary>
public enum ToolGroup
{
    WorkItemsRead,
    WorkItemsWrite,
    Git,
    Test,
    Planning,
    System,
    Pipelines,
    PullRequestsWrite,
    WikiRead,
    WikiWrite,
}

public static class ToolGroupNames
{
    public static string Display(this ToolGroup group) => group switch
    {
        ToolGroup.WorkItemsRead => "Read work items",
        ToolGroup.WorkItemsWrite => "Write work items",
        ToolGroup.Git => "Git",
        ToolGroup.PullRequestsWrite => "Write pull requests",
        ToolGroup.WikiRead => "Read wiki",
        ToolGroup.WikiWrite => "Write wiki",
        ToolGroup.Pipelines => "Pipelines",
        ToolGroup.Test => "Test",
        ToolGroup.Planning => "Planning",
        ToolGroup.System => "System",
        _ => group.ToString(),
    };

    /// <summary>Write groups: default mode Ask, governed by the project write switch and the Write right of their area.</summary>
    public static bool IsWrite(this ToolGroup group) => group is ToolGroup.WorkItemsWrite or ToolGroup.PullRequestsWrite or ToolGroup.WikiWrite;
}
