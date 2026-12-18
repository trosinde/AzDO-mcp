using System.Text.Json;
using System.Text.Json.Serialization;
using AzdoMcp.Core.Infrastructure;
using AzdoMcp.Core.Permissions;
using AzdoMcp.Core.Tools;

namespace AzdoMcp.Core.Connections;

/// <summary>
/// Readable configuration file for export and import (change add-config-export). Connections and projects are
/// identified by name, never by internal ID. Contains no PAT and no machine state (test results, PAT expiry).
/// Every field is optional on import: what is missing stays as it is.
/// </summary>
public sealed class ConfigFile
{
    public const string FormatName = "azdo-mcp-config";

    /// <summary>Always "azdo-mcp-config"; a file without it is rejected.</summary>
    public string? Format { get; set; }

    public int Version { get; set; } = 1;

    public DateTimeOffset? ExportedAt { get; set; }

    /// <summary>Global modes ("Tools &amp; permissions", level "All connections").</summary>
    public ConfigModes? Permissions { get; set; }

    /// <summary>"Ask in the chat of the client when it can" (true) or always the Manager's window (false).</summary>
    public bool? AskInClient { get; set; }

    public List<ConfigConnection>? Connections { get; set; }
}

/// <summary>Explicitly set modes of one level. Keys: tool group or tool name; values "Allowed", "Ask", "Blocked" or "Default".</summary>
public sealed class ConfigModes
{
    public Dictionary<string, string>? Groups { get; set; }

    public Dictionary<string, string>? Tools { get; set; }
}

public sealed class ConfigConnection
{
    public string Name { get; set; } = "";

    /// <summary>"Server" or "Services".</summary>
    public string? ServerType { get; set; }

    public string? CollectionUrl { get; set; }

    public int? ReminderDays { get; set; }

    public ConfigModes? Permissions { get; set; }

    public List<ConfigProject>? Projects { get; set; }
}

public sealed class ConfigProject
{
    public string Name { get; set; } = "";

    /// <summary>Short name the AI uses as project="…".</summary>
    public string? ShortName { get; set; }

    public bool? Default { get; set; }

    public bool? AllowWrite { get; set; }

    public ConfigModes? Permissions { get; set; }
}

/// <summary>What an import would change, and the result to store.</summary>
public sealed class ConfigImportPlan
{
    public List<string> Changes { get; } = [];

    public List<string> Ignored { get; } = [];

    /// <summary>Names of connections the import creates; they need a PAT in the Manager.</summary>
    public List<string> NewConnections { get; } = [];

    internal List<Connection> Connections { get; } = [];

    internal PermissionSettings Permissions { get; set; } = new();

    public bool HasChanges => Changes.Count > 0;

    /// <summary>Lines for the console or the confirmation dialog.</summary>
    public string Describe()
    {
        var lines = new List<string>();
        lines.AddRange(Changes.Count == 0 ? ["Nothing to change."] : Changes);
        lines.AddRange(Ignored.Select(i => "Ignored: " + i));
        if (NewConnections.Count > 0)
        {
            lines.Add($"Enter the PAT for {string.Join(", ", NewConnections)} under “Connections & PATs”.");
        }

        return string.Join(Environment.NewLine, lines);
    }
}

public static class ConfigTransfer
{
    public const string DefaultMode = "Default";

    private static readonly JsonSerializerOptions Options = new(Json.File)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Serialize(ConfigFile file) => JsonSerializer.Serialize(file, Options);

    /// <summary>Reads a configuration file; throws <see cref="ConfigurationException"/> with a readable message.</summary>
    public static ConfigFile Parse(string json)
    {
        ConfigFile? file;
        try
        {
            file = JsonSerializer.Deserialize<ConfigFile>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new ConfigurationException($"Not a valid configuration file: {ex.Message}", ex);
        }

        if (file is null || !string.Equals(file.Format, ConfigFile.FormatName, StringComparison.Ordinal))
        {
            throw new ConfigurationException($"Not an AzDO MCP configuration file (\"format\" must be \"{ConfigFile.FormatName}\").");
        }

        if (file.Version != 1)
        {
            throw new ConfigurationException($"Configuration file version {file.Version} is not supported.");
        }

        return file;
    }

    /// <summary>Everything except PATs: connections, projects and the explicitly set modes of every level.</summary>
    public static ConfigFile Export(IReadOnlyList<Connection> connections, PermissionSettings permissions, DateTimeOffset now) => new()
    {
        Format = ConfigFile.FormatName,
        ExportedAt = now,
        Permissions = Modes(permissions.Groups, permissions.Tools),
        AskInClient = permissions.AsksInClient,
        Connections = connections.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).Select(c => new ConfigConnection
        {
            Name = c.Name,
            ServerType = c.ServerType.ToString(),
            CollectionUrl = c.CollectionUrl,
            ReminderDays = c.ReminderDays,
            Permissions = permissions.Connections.TryGetValue(c.Id, out var cm) ? Modes(cm.Groups, cm.Tools) : null,
            Projects = c.Projects.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).Select(p => new ConfigProject
            {
                Name = p.Name,
                ShortName = p.Alias,
                Default = p.IsDefault,
                AllowWrite = p.AllowWrite,
                Permissions = permissions.Projects.TryGetValue($"{c.Id}/{p.Key}", out var pm) ? Modes(pm.Groups, pm.Tools) : null,
            }).ToList(),
        }).ToList(),
    };

    /// <summary>
    /// Merges the file into the current configuration. Only what the file contains is overwritten; connections,
    /// projects and modes it does not mention stay as they are, nothing is deleted. Unknown tools and groups are ignored.
    /// </summary>
    public static ConfigImportPlan Plan(ConfigFile file, IReadOnlyList<Connection> current, PermissionSettings permissions, DateTimeOffset now)
    {
        var plan = new ConfigImportPlan { Permissions = permissions.Clone() };
        MergeModes(file.Permissions, plan.Permissions.Groups, plan.Permissions.Tools, "all connections", plan);
        if (file.AskInClient is { } askInClient && askInClient != plan.Permissions.AsksInClient)
        {
            plan.Permissions.AskInClient = askInClient;
            plan.Changes.Add(askInClient ? "“Ask in the chat of the client”: on." : "“Ask in the chat of the client”: off – always the approval window.");
        }

        var all = current.Select(c => c.Clone()).ToList();
        foreach (var fc in file.Connections ?? [])
        {
            if (string.IsNullOrWhiteSpace(fc.Name))
            {
                plan.Ignored.Add("a connection without a name");
                continue;
            }

            var connection = all.FirstOrDefault(c => string.Equals(c.Name, fc.Name.Trim(), StringComparison.OrdinalIgnoreCase));
            var isNew = connection is null;
            if (connection is null)
            {
                if (string.IsNullOrWhiteSpace(fc.CollectionUrl))
                {
                    plan.Ignored.Add($"new connection “{fc.Name}” without a collection URL");
                    continue;
                }

                connection = new Connection { Name = fc.Name.Trim() };
                all.Add(connection);
                plan.NewConnections.Add(connection.Name);
            }

            var changes = new List<string>();
            MergeConnection(fc, connection, changes, plan);
            MergeProjects(fc, connection, all, changes, plan, now);
            var modes = plan.Permissions.ForConnection(connection.Id);
            MergeModes(fc.Permissions, modes.Groups, modes.Tools, $"connection “{connection.Name}”", plan);

            if (isNew)
            {
                plan.Changes.Add($"Connection “{connection.Name}”: new ({connection.Projects.Count} projects).");
                plan.Connections.Add(connection);
            }
            else if (changes.Count > 0)
            {
                plan.Changes.Add($"Connection “{connection.Name}”: {string.Join(", ", changes)}.");
                plan.Connections.Add(connection);
            }
        }

        return plan;
    }

    /// <summary>Stores the plan: connections first (all-or-nothing), then the modes.</summary>
    public static void Apply(ConfigImportPlan plan, ConnectionStore connections, PermissionStore permissions)
    {
        connections.ImportAll(plan.Connections);
        permissions.Save(plan.Permissions);
    }

    private static void MergeConnection(ConfigConnection fc, Connection c, List<string> changes, ConfigImportPlan plan)
    {
        if (fc.ServerType is not null)
        {
            if (Enum.TryParse<ServerType>(fc.ServerType, ignoreCase: true, out var type) && Enum.IsDefined(type))
            {
                if (type != c.ServerType)
                {
                    c.ServerType = type;
                    changes.Add("server type");
                }
            }
            else
            {
                plan.Ignored.Add($"server type “{fc.ServerType}” of connection “{fc.Name}”");
            }
        }

        if (!string.IsNullOrWhiteSpace(fc.CollectionUrl) && !string.Equals(fc.CollectionUrl.Trim().TrimEnd('/'), c.CollectionUrl, StringComparison.Ordinal))
        {
            c.CollectionUrl = fc.CollectionUrl.Trim();
            changes.Add("collection URL");
        }

        if (fc.ReminderDays is { } days && days != c.ReminderDays)
        {
            c.ReminderDays = days;
            changes.Add("reminder");
        }
    }

    private static void MergeProjects(ConfigConnection fc, Connection c, List<Connection> all, List<string> changes, ConfigImportPlan plan, DateTimeOffset now)
    {
        foreach (var fp in fc.Projects ?? [])
        {
            if (string.IsNullOrWhiteSpace(fp.Name))
            {
                plan.Ignored.Add($"a project without a name in connection “{c.Name}”");
                continue;
            }

            var project = c.Projects.FirstOrDefault(p => string.Equals(p.Name, fp.Name.Trim(), StringComparison.OrdinalIgnoreCase));
            var what = new List<string>();
            if (project is null)
            {
                project = new ProjectEntry
                {
                    Name = fp.Name.Trim(),
                    Alias = string.IsNullOrWhiteSpace(fp.ShortName)
                        ? ShortName.Suggest(fp.Name, all.SelectMany(x => x.Projects).Select(p => p.Alias))
                        : fp.ShortName.Trim(),
                    AddedAt = now,
                };
                c.Projects.Add(project);
                what.Add("new");
            }
            else if (!string.IsNullOrWhiteSpace(fp.ShortName) && !string.Equals(fp.ShortName.Trim(), project.Alias, StringComparison.OrdinalIgnoreCase))
            {
                what.Add($"short name {project.Alias} → {fp.ShortName.Trim()}");
                project.Alias = fp.ShortName.Trim();
            }

            if (fp.AllowWrite is { } write && write != project.AllowWrite)
            {
                project.AllowWrite = write;
                what.Add(write ? "write switch on" : "write switch off");
            }

            if (fp.Default is { } isDefault && isDefault != project.IsDefault)
            {
                project.IsDefault = isDefault;
                if (isDefault)
                {
                    foreach (var other in all.SelectMany(x => x.Projects).Where(p => !ReferenceEquals(p, project)))
                    {
                        other.IsDefault = false;
                    }
                }

                what.Add(isDefault ? "default project" : "no longer default");
            }

            var modes = plan.Permissions.ForProject($"{c.Id}/{project.Key}");
            MergeModes(fp.Permissions, modes.Groups, modes.Tools, $"project “{project.Name}”", plan);

            if (what.Count > 0)
            {
                changes.Add($"project “{project.Name}” {string.Join(", ", what)}");
            }
        }
    }

    private static void MergeModes(ConfigModes? source, Dictionary<ToolGroup, PermissionMode> groups, Dictionary<string, PermissionMode> tools, string level, ConfigImportPlan plan)
    {
        if (source is null)
        {
            return;
        }

        var changed = 0;
        foreach (var (key, value) in source.Groups ?? [])
        {
            if (!Enum.TryParse<ToolGroup>(key, ignoreCase: true, out var group) || !Enum.IsDefined(group) || group == ToolGroup.System)
            {
                plan.Ignored.Add($"unknown tool group “{key}” ({level})");
                continue;
            }

            changed += Set(groups, group, value, $"mode “{value}” of group “{key}” ({level})", plan);
        }

        foreach (var (key, value) in source.Tools ?? [])
        {
            var tool = ToolCatalog.Find(key);
            if (tool is null || tool.Group == ToolGroup.System)
            {
                plan.Ignored.Add($"unknown tool “{key}” ({level})");
                continue;
            }

            changed += Set(tools, tool.Name, value, $"mode “{value}” of tool “{key}” ({level})", plan);
        }

        if (changed > 0)
        {
            plan.Changes.Add($"Permissions {level}: {changed} modes changed.");
        }
    }

    private static int Set<TKey>(Dictionary<TKey, PermissionMode> target, TKey key, string value, string what, ConfigImportPlan plan)
        where TKey : notnull
    {
        if (string.Equals(value, DefaultMode, StringComparison.OrdinalIgnoreCase))
        {
            return target.Remove(key) ? 1 : 0;
        }

        if (!Enum.TryParse<PermissionMode>(value, ignoreCase: true, out var mode) || !Enum.IsDefined(mode))
        {
            plan.Ignored.Add(what);
            return 0;
        }

        if (target.TryGetValue(key, out var before) && before == mode)
        {
            return 0;
        }

        target[key] = mode;
        return 1;
    }

    private static ConfigModes? Modes(Dictionary<ToolGroup, PermissionMode> groups, Dictionary<string, PermissionMode> tools)
    {
        var g = groups.Where(kv => kv.Key != ToolGroup.System).OrderBy(kv => kv.Key.ToString(), StringComparer.Ordinal)
            .ToDictionary(kv => kv.Key.ToString(), kv => kv.Value.ToString());
        var t = tools.OrderBy(kv => kv.Key, StringComparer.Ordinal).ToDictionary(kv => kv.Key, kv => kv.Value.ToString());
        return g.Count == 0 && t.Count == 0 ? null : new ConfigModes { Groups = g.Count == 0 ? null : g, Tools = t.Count == 0 ? null : t };
    }
}
