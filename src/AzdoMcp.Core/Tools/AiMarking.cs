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

/// <summary>AI marking as read back from a pull request; counts are null when only the label was found.</summary>
internal sealed record ReadMarking(string Level, int? Generated, int? Assisted, int? None, int? WithoutMarking, string Source)
{
    public static ReadMarking FromCounts(int generated, int assisted, int none, int unmarked, string source) => new(
        generated > 0 ? "AI-Generated" : assisted > 0 ? "AI-Assisted" : none > 0 ? "none" : "no AI marking",
        generated, assisted, none, unmarked, source);

    public System.Text.Json.Nodes.JsonObject ToJson() => new()
    {
        ["level"] = Level,
        ["generated"] = Generated,
        ["assisted"] = Assisted,
        ["none"] = None,
        ["withoutMarking"] = WithoutMarking,
        ["source"] = Source,
    };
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

    /// <summary>First character of the compact code; the character itself is version 1 of the encoding.</summary>
    public const char CodeMarker = '§';

    /// <summary>Length of the compact code: marker plus one digit each for generated, assisted, none and without marking.</summary>
    public const int CodeLength = 5;

    private const string Digits = "0123456789abcdefghijklmnopqrstuvwxyz";

    /// <summary>
    /// Compact code "§gane": marker, then the number of generated, assisted, none and unmarked commits, one base-36 digit
    /// each (0–9, a–z; "z" = 35 or more). The level follows from the counts.
    /// </summary>
    public static string Code(AiMarkingSummary s) =>
        new([CodeMarker, Digit(s.Count(AiUsage.Generated)), Digit(s.Count(AiUsage.Assisted)), Digit(s.Count(AiUsage.None)), Digit(s.Unmarked)]);

    /// <summary>
    /// The description as stored: the code on the first line, then the text. An earlier code or AI marking block is replaced.
    /// Throws when the result does not fit into <paramref name="max"/> characters – nothing is shortened.
    /// </summary>
    public static string Description(string? description, AiMarkingSummary s, int max = PullRequestWriteTools.MaxDescription)
    {
        var text = Strip(description);
        var result = text.Length == 0 ? Code(s) : Code(s) + "\n" + text;
        if (result.Length > max)
        {
            throw new ToolArgumentException(TooLongMessage(text.Length, max));
        }

        return result;
    }

    /// <summary>Checks the description before anything is created (the code has a fixed length).</summary>
    public static void CheckLength(string? description, int max = PullRequestWriteTools.MaxDescription)
    {
        var text = Strip(description);
        if (text.Length > 0 && text.Length + CodeLength + 1 > max)
        {
            throw new ToolArgumentException(TooLongMessage(text.Length, max));
        }
    }

    private static string TooLongMessage(int length, int max) =>
        $"Description too long: {length} characters, at most {max - CodeLength - 1} allowed ({max} minus {CodeLength + 1} for the AI marking). Nothing was created – shorten the description.";

    /// <summary>Description without the compact code and without an AI marking block of earlier versions.</summary>
    public static string Strip(string? description)
    {
        var text = (description ?? "").Trim();
        if (CodeLine().Match(text) is { Success: true } m)
        {
            text = text[m.Length..].TrimStart();
        }

        var markerAt = text.IndexOf(BlockMarker, StringComparison.Ordinal);
        if (markerAt >= 0)
        {
            text = text[..markerAt].TrimEnd();
        }

        return text;
    }

    /// <summary>
    /// Reads the AI marking of a pull request: the compact code at the start of the description, else the block of
    /// earlier versions, else only the label. Null when there is none.
    /// </summary>
    public static ReadMarking? Read(string? description, IEnumerable<string> labels)
    {
        var text = (description ?? "").TrimStart();
        if (CodeLine().Match(text) is { Success: true } m)
        {
            var d = m.Groups[1].Value;
            return ReadMarking.FromCounts(Value(d[0]), Value(d[1]), Value(d[2]), Value(d[3]), "code");
        }

        if (text.Contains(BlockMarker, StringComparison.Ordinal))
        {
            var block = text[text.IndexOf(BlockMarker, StringComparison.Ordinal)..];
            int Count(string name) => BlockCount().Matches(block).Where(x => x.Groups[1].Value == name).Select(x => int.Parse(x.Groups[2].Value, CultureInfo.InvariantCulture)).FirstOrDefault();
            var unmarked = BlockUnmarked().Match(block) is { Success: true } u ? int.Parse(u.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
            return ReadMarking.FromCounts(Count("generated"), Count("assisted"), Count("none"), unmarked, "block");
        }

        var label = labels.FirstOrDefault(l => l is "AI-Generated" or "AI-Assisted");
        return label is null ? null : new ReadMarking(label, null, null, null, null, "label");
    }

    private static char Digit(int n) => Digits[Math.Clamp(n, 0, Digits.Length - 1)];

    private static int Value(char c) => Digits.IndexOf(c, StringComparison.Ordinal);

    [GeneratedRegex(@"\n[ \t]*\n")]
    private static partial Regex ParagraphBreak();

    [GeneratedRegex(@"^([A-Za-z0-9][A-Za-z0-9-]*):[ \t]*(.*)$")]
    private static partial Regex TrailerLine();

    [GeneratedRegex(@"^§([0-9a-z]{4})(?=\r?\n|$)")]
    private static partial Regex CodeLine();

    [GeneratedRegex(@"\b(generated|assisted|none) (\d+)")]
    private static partial Regex BlockCount();

    [GeneratedRegex(@"(\d+) commits? without AI marking")]
    private static partial Regex BlockUnmarked();
}
