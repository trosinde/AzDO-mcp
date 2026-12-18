using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AzdoMcp.Core.Connections;
using AzdoMcp.Core.Tools;

namespace AzdoMcp.Core.Azdo;

/// <summary>A person in Azure DevOps as found by account name.</summary>
internal sealed record Identity(string Id, string DisplayName, string? Mail, string? Account = null, string? Domain = null, bool IsActive = true)
{
    /// <summary>Account name as the user writes it: DOMAIN\\account when the domain is known.</summary>
    public string? FullAccount => Account is null ? null : Domain is null || Account.Contains('\\', StringComparison.Ordinal) ? Account : $"{Domain}\\{Account}";

    public override string ToString() => FullAccount is null ? DisplayName : $"{DisplayName} ({FullAccount})";
}

/// <summary>Finds people by account name (identities API) – read only.</summary>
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
    /// The one active person whose account name (with or without domain, e.g. "muster-1" or "EXAMPLE\\muster-1") equals
    /// <paramref name="who"/>. Display names and mail addresses are not accepted because they can belong to several
    /// people; the error lists the account names of similar people so the right one can be chosen.
    /// </summary>
    public static async Task<Identity> ResolveAsync(AzdoClient c, string who, CancellationToken ct)
    {
        var query = who.Trim();
        if (query.Length == 0)
        {
            throw new ToolArgumentException("Empty account name for a person.");
        }

        var account = WithoutDomain(query);
        var domain = query.Contains('\\', StringComparison.Ordinal) ? query[..query.LastIndexOf('\\')] : null;
        var people = (await QueryAsync(c, account, ct).ConfigureAwait(false)).Where(i => i.IsActive).ToList();

        // With a domain, an identity whose domain is known must have that domain.
        var exact = people.Where(i => i.Account is not null
            && string.Equals(WithoutDomain(i.Account), account, StringComparison.OrdinalIgnoreCase)
            && (domain is null || i.Domain is null || string.Equals(i.Domain, domain, StringComparison.OrdinalIgnoreCase))).ToList();
        if (exact.Count == 1)
        {
            return exact[0];
        }

        if (exact.Count > 1)
        {
            throw new ToolArgumentException($"Account name “{query}” is not unique ({string.Join(", ", exact.Take(5))}). Use DOMAIN\\account.");
        }

        var hint = people.Count == 0 ? "" : $" Similar: {string.Join(", ", people.Take(5))}.";
        throw new ToolArgumentException($"No person with account name “{query}”.{hint} Use the account name (e.g. “muster-1”), not the display name or mail address – find_identities lists the accounts for a name.");
    }

    /// <summary>
    /// People (no groups) whose display name, mail or account matches the free text, with their account names –
    /// so the user can choose the right account before adding reviewers or mentions.
    /// </summary>
    public static Task<List<Identity>> SearchAsync(AzdoClient c, string text, CancellationToken ct)
    {
        var query = text.Trim();
        return query.Length < 2
            ? throw new ToolArgumentException("Give at least 2 characters of a name, mail address or account.")
            : QueryAsync(c, query, ct);
    }

    private static async Task<List<Identity>> QueryAsync(AzdoClient c, string filter, CancellationToken ct)
    {
        var result = await c.GetAsync(
            $"{BaseUrl(c)}/_apis/identities?searchFilter=General&filterValue={Uri.EscapeDataString(filter)}&queryMembership=None&api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false);
        return (result?["value"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Where(i => i["isContainer"]?.GetValue<bool>() != true)
            .Select(i => new Identity(
                Shape.Str(i["id"]) ?? "",
                Shape.Str(i["providerDisplayName"]) ?? Shape.Str(i["customDisplayName"]) ?? filter,
                Shape.Str(i["properties"]?["Mail"]?["$value"]),
                Shape.Str(i["properties"]?["Account"]?["$value"]),
                Shape.Str(i["properties"]?["Domain"]?["$value"]),
                i["isActive"]?.GetValue<bool>() != false))
            .Where(i => i.Id.Length > 0)
            .DistinctBy(i => i.Id)
            .ToList();
    }

    private static string WithoutDomain(string account) => account[(account.LastIndexOf('\\') + 1)..];
}

/// <summary>
/// Turns @{account} written by the assistant into Azure DevOps mentions (@&lt;id&gt;) so the person is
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

    private static string Who(Match m) => m.Groups["account"].Value.Trim();

    // @{account}, e.g. @{muster-1} or @{EXAMPLE\muster-1}; the account name is resolved exactly.
    [GeneratedRegex(@"(?<![\w.@])@\{(?<account>[^{}\r\n]{1,100})\}")]
    private static partial Regex Mention();

    [GeneratedRegex(@"```[\s\S]*?```|`[^`\r\n]*`")]
    private static partial Regex Code();
}
