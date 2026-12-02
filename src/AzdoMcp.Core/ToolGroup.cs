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
}

public static class ToolGroupNames
{
    public static string Display(this ToolGroup group) => group switch
    {
        ToolGroup.WorkItemsRead => "Read work items",
        ToolGroup.WorkItemsWrite => "Write work items",
        ToolGroup.Git => "Git",
        ToolGroup.Pipelines => "Pipelines",
        ToolGroup.Test => "Test",
        ToolGroup.Planning => "Planning",
        ToolGroup.System => "System",
        _ => group.ToString(),
    };
}
