using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AzdoMcp.Core.Connections;
using AzdoMcp.Core.Tools;

namespace AzdoMcp.Core.Azdo;

/// <summary>A person in Azure DevOps as found by name or mail address.</summary>
internal sealed record Identity(string Id, string DisplayName, string? Mail)
{
    public override string ToString() => Mail is null ? DisplayName : $"{DisplayName} <{Mail}>";
}

/// <summary>Finds people by display name or mail address (identities API) – read only.</summary>
internal static class Identities
{
    /// <summary>Where the identities API lives: the collection on Server, the vssps host on Services.</summary>
    public static string BaseUrl(AzdoClient c)
    {
        var url = c.CollectionUrl.TrimEnd('/');
        if (c.Connection.ServerType != ServerType.Services || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return url;
        }

        if (uri.Host.Equals("dev.azure.com", StringComparison.OrdinalIgnoreCase))
        {
            return $"{uri.Scheme}://vssps.dev.azure.com{uri.AbsolutePath.TrimEnd('/')}";
        }

        if (uri.Host.EndsWith(".visualstudio.com", StringComparison.OrdinalIgnoreCase))
        {
            var org = uri.Host[..uri.Host.IndexOf('.', StringComparison.Ordinal)];
            return $"{uri.Scheme}://{org}.vssps.visualstudio.com";
        }

        return url;
    }

    /// <summary>
    /// Exactly one active person for a display name or mail address. Several hits are narrowed to an exact match of
    /// mail or name; otherwise the error lists the candidates and nothing happens.
    /// </summary>
    public static async Task<Identity> ResolveAsync(AzdoClient c, string who, CancellationToken ct)
    {
        var query = who.Trim();
        if (query.Length == 0)
        {
            throw new ToolArgumentException("Empty name for a person.");
        }

        var result = await c.GetAsync(
            $"{BaseUrl(c)}/_apis/identities?searchFilter=General&filterValue={Uri.EscapeDataString(query)}&queryMembership=None&api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false);
        var people = (result?["value"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Where(i => i["isActive"]?.GetValue<bool>() != false && i["isContainer"]?.GetValue<bool>() != true)
            .Select(i => new Identity(
                Shape.Str(i["id"]) ?? "",
                Shape.Str(i["providerDisplayName"]) ?? Shape.Str(i["customDisplayName"]) ?? query,
                Shape.Str(i["properties"]?["Mail"]?["$value"])))
            .Where(i => i.Id.Length > 0)
            .DistinctBy(i => i.Id)
            .ToList();

        if (people.Count > 1)
        {
            var exact = people.Where(i => string.Equals(i.Mail, query, StringComparison.OrdinalIgnoreCase)
                || string.Equals(i.DisplayName, query, StringComparison.OrdinalIgnoreCase)).ToList();
            if (exact.Count == 1)
            {
                return exact[0];
            }
        }

        return people.Count switch
        {
            1 => people[0],
            0 => throw new ToolArgumentException($"No person found for “{query}”. Use the full name or the mail address."),
            _ => throw new ToolArgumentException($"“{query}” is not unique ({people.Count} people): {string.Join(", ", people.Take(5))}. Use the mail address."),
        };
    }
}

/// <summary>
/// Turns @{Name}, @{mail} and @mail written by the assistant into Azure DevOps mentions (@&lt;id&gt;) so the person is
/// notified. Mentions that are already IDs stay; an unknown person is an error, nothing is left half-converted.
/// </summary>
internal static partial class Mentions
{
    public static async Task<(string Text, IReadOnlyList<Identity> People)> ExpandAsync(AzdoClient c, string? text, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains('@', StringComparison.Ordinal))
        {
            return (text ?? "", []);
        }

        // Code (```blocks``` and `inline`) is left alone, e.g. a PowerShell hashtable @{ … }.
        var code = Code().Matches(text).Select(m => (m.Index, End: m.Index + m.Length)).ToList();
        bool InCode(Match m) => code.Any(r => m.Index >= r.Index && m.Index < r.End);
        var matches = Mention().Matches(text).Where(m => !InCode(m)).ToList();
        if (matches.Count == 0)
        {
            return (text, []);
        }

        var resolved = new Dictionary<string, Identity>(StringComparer.OrdinalIgnoreCase);
        foreach (var who in matches.Select(Who).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            resolved[who] = await Identities.ResolveAsync(c, who, ct).ConfigureAwait(false);
        }

        var expanded = Mention().Replace(text, m => InCode(m) ? m.Value : $"@<{resolved[Who(m)].Id}>");
        return (expanded, resolved.Values.DistinctBy(i => i.Id).ToList());
    }

    private static string Who(Match m) => (m.Groups["braced"].Success ? m.Groups["braced"].Value : m.Groups["mail"].Value).Trim();

    // @{Max Muster} or @{max.muster@example.com} or @max.muster@example.com (an @ not preceded by a word character).
    [GeneratedRegex(@"(?<![\w.@])@(?:\{(?<braced>[^{}\r\n]{1,100})\}|(?<mail>[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}))")]
    private static partial Regex Mention();

    [GeneratedRegex(@"```[\s\S]*?```|`[^`\r\n]*`")]
    private static partial Regex Code();
}
