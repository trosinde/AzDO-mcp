using AzdoMcp.Core.Connections;
using AzdoMcp.Core.Permissions;

namespace AzdoMcp.Server;

/// <summary>
/// azdo-mcp config export [&lt;file&gt;] | config import &lt;file&gt; – configuration without PATs
/// (change add-config-export). The import applies at once and lists what it changed.
/// </summary>
internal static class ConfigCommand
{
    public const string Usage = "Usage: azdo-mcp config export [<file>] | azdo-mcp config import <file>";

    public static int Run(string[] args, ConnectionStore store, PermissionStore permissions, TextWriter output, TextWriter error, DateTimeOffset now)
    {
        var rest = args.SkipWhile(a => a != "config").Skip(1).ToList();
        var verb = rest.FirstOrDefault();
        var file = rest.Skip(1).FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal));
        try
        {
            switch (verb)
            {
                case "export":
                    var json = ConfigTransfer.Serialize(ConfigTransfer.Export(store.GetAll(), permissions.Get(), now));
                    if (file is null)
                    {
                        output.WriteLine(json);
                    }
                    else
                    {
                        File.WriteAllText(file, json);
                        error.WriteLine($"Configuration exported to {file} (without PATs).");
                    }

                    return 0;
                case "import" when file is not null:
                    var plan = ConfigTransfer.Plan(ConfigTransfer.Parse(File.ReadAllText(file)), store.GetAll(), permissions.Get(), now);
                    if (plan.HasChanges)
                    {
                        ConfigTransfer.Apply(plan, store, permissions);
                    }

                    output.WriteLine(plan.Describe());
                    return 0;
                default:
                    error.WriteLine(Usage);
                    return 2;
            }
        }
        catch (Exception ex) when (ex is ConfigurationException or ConnectionValidationException or IOException or UnauthorizedAccessException)
        {
            error.WriteLine(ex.Message);
            return 1;
        }
    }
}
