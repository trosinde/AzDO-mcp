using System.Text.Json.Nodes;
using AzdoMcp.Core;
using AzdoMcp.Core.Connections;
using AzdoMcp.Core.Permissions;

namespace AzdoMcp.Tests;

/// <summary>Change add-config-export: export without PATs, partial import.</summary>
public class ConfigTransferTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 9, 0, 0, TimeSpan.Zero);

    private static string Export(Harness h) =>
        ConfigTransfer.Serialize(ConfigTransfer.Export(h.Store.GetAll(), h.Permissions.Get(), Now));

    private static ConfigImportPlan Import(Harness h, string json, bool apply = true)
    {
        var plan = ConfigTransfer.Plan(ConfigTransfer.Parse(json), h.Store.GetAll(), h.Permissions.Get(), Now);
        if (apply)
        {
            ConfigTransfer.Apply(plan, h.Store, h.Permissions);
        }

        return plan;
    }

    private static void SetModes(Harness h)
    {
        var shop = h.Proj("SHOP");
        h.Permissions.Update(s =>
        {
            s.Groups[ToolGroup.WorkItemsWrite] = PermissionMode.Blocked;
            s.Tools["update_work_item"] = PermissionMode.Ask;
            s.ForConnection(shop.Connection.Id).Groups[ToolGroup.Git] = PermissionMode.Blocked;
            s.ForProject(shop.PermissionKey).Tools["update_work_item"] = PermissionMode.Allowed;
        });
    }

    [Fact]
    public void Export_contains_no_pat_and_no_internal_ids()
    {
        using var h = new Harness("SHOP", "OPS");
        SetModes(h);

        var json = Export(h);

        Assert.DoesNotContain(Fake.Pat, json, StringComparison.Ordinal);
        Assert.Null(JsonNode.Parse(json)!["connections"]![0]!["pat"]);
        foreach (var c in h.Store.GetAll())
        {
            Assert.DoesNotContain(c.Id, json, StringComparison.Ordinal);
        }

        Assert.Contains("\"format\": \"azdo-mcp-config\"", json, StringComparison.Ordinal);
        Assert.Contains("\"shortName\": \"SHOP\"", json, StringComparison.Ordinal);
        Assert.Contains("\"WorkItemsWrite\": \"Blocked\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Round_trip_into_an_empty_configuration()
    {
        using var source = new Harness("SHOP", "OPS");
        SetModes(source);
        var json = Export(source);

        using var target = new Harness();
        var plan = Import(target, json);

        Assert.Equal(["OPS", "SHOP"], plan.NewConnections.Order());
        Assert.Equal(2, target.Store.GetAll().Count);
        Assert.False(target.Store.HasPat(target.Conn("SHOP").Id));
        var s = target.Permissions.Get();
        var shop = target.Proj("SHOP");
        Assert.Equal(PermissionMode.Blocked, s.Groups[ToolGroup.WorkItemsWrite]);
        Assert.Equal(PermissionMode.Ask, s.Tools["update_work_item"]);
        Assert.Equal(PermissionMode.Blocked, s.Connections[shop.Connection.Id].Groups[ToolGroup.Git]);
        Assert.Equal(PermissionMode.Allowed, s.Projects[shop.PermissionKey].Tools["update_work_item"]);
    }

    [Fact]
    public void Import_keeps_the_pat_of_an_existing_connection()
    {
        using var h = new Harness("SHOP");
        var json = Export(h).Replace("\"allowWrite\": true", "\"allowWrite\": false", StringComparison.Ordinal);

        Import(h, json);

        Assert.False(h.Proj("SHOP").Project.AllowWrite);
        Assert.Equal(Fake.Pat, h.Store.GetPat(h.Conn("SHOP")));
    }

    [Fact]
    public void Only_what_the_file_contains_is_overwritten()
    {
        using var h = new Harness("SHOP", "OPS");
        SetModes(h);
        var ops = h.Proj("OPS");
        h.Permissions.Update(s => s.ForProject(ops.PermissionKey).Groups[ToolGroup.Git] = PermissionMode.Ask);

        // A cut-down file: only project SHOP, one tool mode.
        var json = """
            {
              "format": "azdo-mcp-config",
              "version": 1,
              "connections": [
                { "name": "SHOP", "projects": [ { "name": "SHOP", "allowWrite": false, "permissions": { "tools": { "update_work_item": "Blocked" } } } ] }
              ]
            }
            """;
        Import(h, json);

        var s = h.Permissions.Get();
        Assert.Equal(PermissionMode.Blocked, s.Projects[h.Proj("SHOP").PermissionKey].Tools["update_work_item"]);
        Assert.False(h.Proj("SHOP").Project.AllowWrite);
        // untouched: OPS, global and connection modes, collection URL
        Assert.True(h.Proj("OPS").Project.AllowWrite);
        Assert.Equal(PermissionMode.Ask, s.Projects[ops.PermissionKey].Groups[ToolGroup.Git]);
        Assert.Equal(PermissionMode.Blocked, s.Groups[ToolGroup.WorkItemsWrite]);
        Assert.Equal(PermissionMode.Blocked, s.Connections[h.Conn("SHOP").Id].Groups[ToolGroup.Git]);
        Assert.Equal(2, h.Store.GetAll().Count);
    }

    [Fact]
    public void Tools_not_in_the_file_keep_their_default()
    {
        using var h = new Harness("SHOP");
        var json = """
            { "format": "azdo-mcp-config", "version": 1, "permissions": { "tools": { "update_work_item": "Blocked" } } }
            """;

        Import(h, json);

        var s = h.Permissions.Get();
        Assert.Equal(["update_work_item"], s.Tools.Keys);
        Assert.Empty(s.Groups);
    }

    [Fact]
    public void Unknown_tools_groups_and_modes_are_ignored()
    {
        using var h = new Harness("SHOP");
        var json = """
            {
              "format": "azdo-mcp-config", "version": 1,
              "permissions": {
                "groups": { "Wiki": "Blocked", "Git": "Maybe" },
                "tools": { "removed_tool": "Blocked", "update_work_item": "Blocked" }
              }
            }
            """;

        var plan = Import(h, json);

        Assert.Equal(["update_work_item"], h.Permissions.Get().Tools.Keys);
        Assert.Empty(h.Permissions.Get().Groups);
        Assert.Contains(plan.Ignored, i => i.Contains("removed_tool", StringComparison.Ordinal));
        Assert.Contains(plan.Ignored, i => i.Contains("Wiki", StringComparison.Ordinal));
        Assert.Contains(plan.Ignored, i => i.Contains("Maybe", StringComparison.Ordinal));
    }

    [Fact]
    public void Wiki_modes_are_exported_and_imported()
    {
        using var source = new Harness("SHOP");
        source.Permissions.Update(s =>
        {
            s.Groups[ToolGroup.WikiWrite] = PermissionMode.Allowed;
            s.Tools["delete_wiki_page"] = PermissionMode.Blocked;
        });

        using var target = new Harness("SHOP");
        Import(target, Export(source));

        Assert.Equal(PermissionMode.Allowed, target.Permissions.Get().Groups[ToolGroup.WikiWrite]);
        Assert.Equal(PermissionMode.Blocked, target.Permissions.Get().Tools["delete_wiki_page"]);
    }

    [Fact]
    public void Default_removes_an_explicit_mode()
    {
        using var h = new Harness("SHOP");
        SetModes(h);
        var json = """
            { "format": "azdo-mcp-config", "version": 1, "permissions": { "groups": { "WorkItemsWrite": "Default" } } }
            """;

        Import(h, json);

        Assert.False(h.Permissions.Get().Groups.ContainsKey(ToolGroup.WorkItemsWrite));
    }

    [Fact]
    public void A_project_missing_locally_is_added()
    {
        using var h = new Harness("SHOP");
        var json = """
            { "format": "azdo-mcp-config", "version": 1,
              "connections": [ { "name": "SHOP", "projects": [ { "name": "Musterlab", "shortName": "LAB" } ] } ] }
            """;

        var plan = Import(h, json);

        var lab = h.Proj("LAB");
        Assert.Equal("Musterlab", lab.Project.Name);
        Assert.False(lab.Project.AllowWrite);
        Assert.Contains(plan.Changes, c => c.Contains("Musterlab", StringComparison.Ordinal));
    }

    [Fact]
    public void Without_apply_nothing_changes()
    {
        using var h = new Harness("SHOP");
        var before = File.ReadAllText(Path.Combine(h.Dir.Path, "connections.json"));
        var json = Export(h).Replace("\"allowWrite\": true", "\"allowWrite\": false", StringComparison.Ordinal);

        var plan = Import(h, json, apply: false);

        Assert.True(plan.HasChanges);
        Assert.Equal(before, File.ReadAllText(Path.Combine(h.Dir.Path, "connections.json")));
    }

    [Fact]
    public void Alias_conflict_imports_nothing()
    {
        using var h = new Harness("SHOP", "OPS");
        var json = """
            { "format": "azdo-mcp-config", "version": 1,
              "permissions": { "tools": { "update_work_item": "Blocked" } },
              "connections": [ { "name": "OPS", "projects": [ { "name": "OPS", "shortName": "SHOP" } ] } ] }
            """;
        var plan = ConfigTransfer.Plan(ConfigTransfer.Parse(json), h.Store.GetAll(), h.Permissions.Get(), Now);

        Assert.Throws<ConnectionValidationException>(() => ConfigTransfer.Apply(plan, h.Store, h.Permissions));
        Assert.Equal("OPS", h.Proj("OPS").Alias);
        Assert.Empty(h.Permissions.Get().Tools);
    }

    [Fact]
    public void Command_line_import_applies_without_preview()
    {
        using var h = new Harness("SHOP");
        var file = Path.Combine(h.Dir.Path, "azdo-mcp-config.json");
        File.WriteAllText(file, Export(h).Replace("\"allowWrite\": true", "\"allowWrite\": false", StringComparison.Ordinal));
        var output = new StringWriter();
        var error = new StringWriter();

        var code = AzdoMcp.Server.ConfigCommand.Run(["config", "import", file], h.Store, h.Permissions, output, error, Now);

        Assert.Equal(0, code);
        Assert.False(h.Proj("SHOP").Project.AllowWrite);
        Assert.Contains("write switch off", output.ToString(), StringComparison.Ordinal);
        Assert.Equal("", error.ToString());
    }

    [Fact]
    public void Command_line_export_without_file_writes_to_stdout()
    {
        using var h = new Harness("SHOP");
        var output = new StringWriter();

        var code = AzdoMcp.Server.ConfigCommand.Run(["config", "export"], h.Store, h.Permissions, output, new StringWriter(), Now);

        Assert.Equal(0, code);
        Assert.Equal("SHOP", ConfigTransfer.Parse(output.ToString()).Connections![0].Name);
    }

    [Theory]
    [InlineData("{ \"version\": 1 }")]
    [InlineData("{ \"format\": \"azdo-mcp-config\", \"version\": 2 }")]
    [InlineData("not json")]
    public void Foreign_files_are_rejected(string json) =>
        Assert.Throws<ConfigurationException>(() => ConfigTransfer.Parse(json));
}
