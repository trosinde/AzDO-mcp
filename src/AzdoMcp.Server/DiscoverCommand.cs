using AzdoMcp.Core.Azdo;
using AzdoMcp.Core.Connections;
using AzdoMcp.Core.Discovery;
using AzdoMcp.Core.Permissions;

namespace AzdoMcp.Server;

/// <summary>
/// azdo-mcp discover &lt;verbindung&gt; [--apply] – CLI counterpart of the Manager's project discovery.
/// Without --apply nothing is changed. Never prints the PAT.
/// </summary>
internal static class DiscoverCommand
{
    public static async Task<int> RunAsync(string[] args, ConnectionStore store, AzdoClientFactory clients, TextWriter output, TextWriter error, PermissionSettings? permissions = null, CancellationToken ct = default)
    {
        var rest = args.SkipWhile(a => a != "discover").Skip(1).ToList();
        var apply = rest.Remove("--apply");
        var name = rest.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal));

        IReadOnlyList<Connection> all;
        try
        {
            all = store.GetAll();
        }
        catch (ConfigurationException ex)
        {
            error.WriteLine(ex.Message);
            return 1;
        }

        var connection = name is null ? null : store.FindConnection(name);
        if (connection is null)
        {
            error.WriteLine(name is null ? "Usage: azdo-mcp discover <connection> [--apply]" : $"Unknown connection “{name}”.");
            error.WriteLine(all.Count == 0 ? "No connection configured." : "Connections: " + string.Join(", ", all.Select(c => c.Name)));
            return 1;
        }

        string pat;
        try
        {
            pat = store.GetPat(connection);
        }
        catch (SecretUnreadableException ex)
        {
            error.WriteLine(ex.Message);
            return 1;
        }

        DiscoveryResult result;
        try
        {
            result = await new ProjectDiscovery(clients).DiscoverAsync(connection, pat, ct).ConfigureAwait(false);
        }
        catch (AzdoApiException ex)
        {
            error.WriteLine(SecretScrubber.Scrub(ex.Message, pat));
            return 1;
        }

        var diff = DiscoveryMerger.Diff(connection, result);
        output.WriteLine($"Connection {connection.Name} · {connection.Host}{(result.UserName is null ? "" : " · signed in as " + result.UserName)}");
        output.WriteLine("PAT scope (read/write): " + string.Join(" · ", Access.Areas.Select(a => $"{a.Display()} {Cell(result.PatScope[a])}")));
        foreach (var note in result.Notes)
        {
            output.WriteLine("Note: " + note);
        }

        output.WriteLine();
        output.WriteLine("Permissions per area as read/write: yes, no, n/a = not testable, ? = not checked yet.");
        output.WriteLine($"{"Project",-32} {"Work items",-13} {"Code",-13} {"Pipelines",-13} {"Test",-13} {"Iterations",-13} {"Wiki",-13} Status");
        foreach (var d in result.Projects)
        {
            var status = diff.New.Contains(d) ? "new"
                : diff.Changed.Any(c => c.Now == d) ? "changed"
                : "configured";
            if (!diff.New.Contains(d) && connection.Projects.FirstOrDefault(p => p.AzdoId == d.AzdoId || p.Name.Equals(d.Name, StringComparison.OrdinalIgnoreCase)) is { } entry)
            {
                var updated = entry.Clone();
                updated.ProjectRights = d.ProjectRights;
                var scoped = connection.Clone();
                scoped.PatScope = result.PatScope;
                status += " · " + ProjectAccessStatus.For(new ProjectRef(scoped, updated), permissions ?? new PermissionSettings()).Text;
            }
            output.WriteLine($"{Trim(d.Name, 32),-32} {Cell(d.Effective[AccessArea.WorkItems]),-13} {Cell(d.Effective[AccessArea.Code]),-13} {Cell(d.Effective[AccessArea.Pipelines]),-13} {Cell(d.Effective[AccessArea.Test]),-13} {Cell(d.Effective[AccessArea.Iterations]),-13} {Cell(d.Effective[AccessArea.Wiki]),-13} {status}");
        }

        foreach (var m in diff.Missing)
        {
            output.WriteLine($"{Trim(m.Name, 32),-32} {"",-13} {"",-13} {"",-13} {"",-13} {"",-13} {"",-13} no longer visible");
        }

        output.WriteLine();
        if (!apply)
        {
            output.WriteLine($"{diff.New.Count} new, {diff.Changed.Count} changed, {diff.Missing.Count} no longer visible. Nothing changed – apply with --apply.");
            return 0;
        }

        var choices = DiscoveryMerger.DefaultChoices(diff, store.SuggestAlias);
        var merged = DiscoveryMerger.Apply(connection, result, choices);
        store.Save(merged.Connection, null);
        output.WriteLine($"Applied: {choices.Count} new projects (read allowed, write ask, write switch off), permissions of {diff.Changed.Count + diff.Unchanged.Count} projects updated, {diff.Missing.Count} marked as no longer visible.");
        return 0;
    }

    private static string Cell(AreaAccess a) => $"{a.Read.Display()}/{a.Write.Display()}";

    private static string Trim(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}
