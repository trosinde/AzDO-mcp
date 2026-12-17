using AzdoMcp.Core.Connections;
using AzdoMcp.Core.Permissions;

namespace AzdoMcp.Server;

/// <summary>
/// azdo-mcp config export [&lt;file&gt;] | config import &lt;file&gt; [--apply] – configuration without PATs
/// (change add-config-export). Without --apply an import changes nothing.
/// </summary>
internal static class ConfigCommand
{
    public const string Usage = "Usage: azdo-mcp config export [<file>] | azdo-mcp config import <file> [--apply]";

    public static int Run(string[] args, ConnectionStore store, PermissionStore permissions, TextWriter output, TextWriter error, DateTimeOffset now)
    {
        var rest = args.SkipWhile(a => a != "config").Skip(1).ToList();
        var apply = rest.Remove("--apply");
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
                    output.WriteLine(plan.Describe());
                    if (!apply)
                    {
                        if (plan.HasChanges)
                        {
                            output.WriteLine("Nothing changed – apply with --apply.");
                        }

                        return 0;
                    }

                    if (plan.HasChanges)
                    {
                        ConfigTransfer.Apply(plan, store, permissions);
                        output.WriteLine("Applied.");
                    }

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
