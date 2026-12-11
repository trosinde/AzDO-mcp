using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AzdoMcp.Core.Tools;

/// <summary>Value of the commit trailer <c>AI-Usage</c>.</summary>
internal enum AiUsage
{
    None,
    Assisted,
    Generated,
}

/// <summary>AI marking of one commit; <see cref="Usage"/> is null when the commit has no valid <c>AI-Usage</c> trailer.</summary>
internal sealed record CommitMarking(string CommitId, AiUsage? Usage, string? Tool, string? Model);

/// <summary>AI marking of the commits of a pull request.</summary>
internal sealed record AiMarkingSummary(IReadOnlyList<CommitMarking> Commits, bool Truncated)
{
    public static readonly AiMarkingSummary Empty = new([], false);

    public int Count(AiUsage usage) => Commits.Count(c => c.Usage == usage);

    public int Unmarked => Commits.Count(c => c.Usage is null);

    /// <summary>Highest level of the marked commits; null when no commit is marked.</summary>
    public AiUsage? Level =>
        Count(AiUsage.Generated) > 0 ? AiUsage.Generated
        : Count(AiUsage.Assisted) > 0 ? AiUsage.Assisted
        : Count(AiUsage.None) > 0 ? AiUsage.None
        : null;

    public string LevelText => Level switch
    {
        AiUsage.Generated => "AI-Generated",
        AiUsage.Assisted => "AI-Assisted",
        AiUsage.None => "none",
        _ => "no AI marking",
    };

    /// <summary>Pull request label, or null for "none" and unmarked commits.</summary>
    public string? Label => Level switch
    {
        AiUsage.Generated => "AI-Generated",
        AiUsage.Assisted => "AI-Assisted",
        _ => null,
    };

    public IReadOnlyList<string> Tools => Distinct(Commits.Select(c => c.Tool));

    public IReadOnlyList<string> Models => Distinct(Commits.SelectMany(c => (c.Model ?? "").Split(',')));

    /// <summary>"3 (generated 1, assisted 2)": all commits, then the marked ones per value.</summary>
    public string CountText
    {
        get
        {
            var parts = new List<string>();
            foreach (var (usage, name) in new[] { (AiUsage.Generated, "generated"), (AiUsage.Assisted, "assisted"), (AiUsage.None, "none") })
            {
                if (Count(usage) is var n and > 0)
                {
                    parts.Add($"{name} {n}");
                }
            }

            return parts.Count == 0 ? $"{Commits.Count}" : $"{Commits.Count} ({string.Join(", ", parts)})";
        }
    }

    public string UnmarkedText => Unmarked == 1 ? "1 commit without AI marking" : $"{Unmarked} commits without AI marking";

    /// <summary>Same commits with the same values (order ignored).</summary>
    public bool SameAs(AiMarkingSummary other) =>
        Commits.Count == other.Commits.Count
        && Commits.OrderBy(c => c.CommitId, StringComparer.Ordinal).SequenceEqual(other.Commits.OrderBy(c => c.CommitId, StringComparer.Ordinal));

    private static List<string> Distinct(IEnumerable<string?> values) =>
        values.Select(v => v?.Trim()).Where(v => !string.IsNullOrEmpty(v)).Select(v => v!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
}

/// <summary>Reads the AI marking trailers of commit messages and builds the pull request texts.</summary>
internal static partial class AiMarking
{
    public const string UsageKey = "AI-Usage";
    public const string ToolKey = "AI-Tool";
    public const string ModelKey = "AI-Model";

    /// <summary>First line of the description block; marks the block as written by the server.</summary>
    public const string BlockMarker = "<!-- ai-marking -->";

    /// <summary>Trailers of a commit message: the <c>Key: value</c> lines of its last paragraph (keys case-insensitive, first wins).</summary>
    public static IReadOnlyDictionary<string, string> Trailers(string? message)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(message))
        {
            return result;
        }

        var paragraphs = ParagraphBreak().Split(message.ReplaceLineEndings("\n").Trim());
        foreach (var line in paragraphs[^1].Split('\n'))
        {
            var m = TrailerLine().Match(line.TrimEnd());
            if (m.Success)
            {
                result.TryAdd(m.Groups[1].Value, m.Groups[2].Value.Trim());
            }
        }

        return result;
    }

    public static CommitMarking Parse(string commitId, string? message)
    {
        var t = Trailers(message);
        AiUsage? usage = t.TryGetValue(UsageKey, out var u) ? u switch
        {
            "none" => AiUsage.None,
            "assisted" => AiUsage.Assisted,
            "generated" => AiUsage.Generated,
            _ => null,
        } : null;

        return new CommitMarking(commitId, usage, t.GetValueOrDefault(ToolKey), t.GetValueOrDefault(ModelKey));
    }

    /// <summary>Short text for the approval window, e.g. "AI-Generated (2 commits: generated 1, assisted 1)".</summary>
    public static string PreviewText(AiMarkingSummary s)
    {
        if (s.Commits.Count == 0)
        {
            return "no commits to merge";
        }

        var counts = s.CountText;
        var detail = counts.Contains('(') ? counts.Replace(" (", " commits: ", StringComparison.Ordinal).TrimEnd(')') : $"{counts} commits";
        if (s.Commits.Count == 1)
        {
            detail = detail.Replace("1 commits", "1 commit", StringComparison.Ordinal);
        }

        var text = new StringBuilder($"{s.LevelText} ({detail})");
        if (s.Unmarked > 0)
        {
            text.Append(CultureInfo.InvariantCulture, $"; {s.UnmarkedText}");
        }

        if (s.Models.Count > 0)
        {
            text.Append(CultureInfo.InvariantCulture, $"; models {string.Join(", ", s.Models)}");
        }

        if (s.Truncated)
        {
            text.Append(CultureInfo.InvariantCulture, $"; only the newest {PullRequestWriteTools.MaxCommits} commits checked");
        }

        return text.ToString();
    }

    /// <summary>The block appended to the pull request description.</summary>
    public static string Block(AiMarkingSummary s)
    {
        var lines = new List<string>
        {
            BlockMarker,
            "---",
            "**AI marking** (set by AzDO MCP Manager)",
            $"- Level: {s.LevelText}",
            $"- Commits: {s.CountText}",
        };

        if (s.Unmarked > 0)
        {
            lines.Add($"- {s.UnmarkedText}");
        }

        if (s.Tools.Count > 0)
        {
            lines.Add($"- Tools: {string.Join(", ", s.Tools)}");
        }

        if (s.Models.Count > 0)
        {
            lines.Add($"- Models: {string.Join(", ", s.Models)}");
        }

        if (s.Truncated)
        {
            lines.Add($"- Only the newest {PullRequestWriteTools.MaxCommits} commits were checked.");
        }

        return string.Join("\n", lines);
    }

    /// <summary>Description plus block, at most <paramref name="max"/> characters; a long description is shortened with "…".</summary>
    public static string Description(string? description, AiMarkingSummary s, int max = PullRequestWriteTools.MaxDescription)
    {
        var block = Block(s);
        var text = (description ?? "").TrimEnd();
        var markerAt = text.IndexOf(BlockMarker, StringComparison.Ordinal);
        if (markerAt >= 0)
        {
            text = text[..markerAt].TrimEnd();
        }

        if (text.Length == 0)
        {
            return block.Length <= max ? block : block[..max];
        }

        var room = max - block.Length - 2;
        if (room <= 1)
        {
            return block.Length <= max ? block : block[..max];
        }

        if (text.Length > room)
        {
            text = text[..(room - 1)].TrimEnd() + "…";
        }

        return text + "\n\n" + block;
    }

    [GeneratedRegex(@"\n[ \t]*\n")]
    private static partial Regex ParagraphBreak();

    [GeneratedRegex(@"^([A-Za-z0-9][A-Za-z0-9-]*):[ \t]*(.*)$")]
    private static partial Regex TrailerLine();
}
