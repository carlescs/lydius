namespace Lydius.Cli.Snippets;

/// <summary>
/// Finds where a fixed finding's code is in the current version of its file (ADR 0041). The baseline's snippet (a few
/// lines of context around the finding) usually survives the fix in part: the lines around it stay, the lines of the
/// finding change. Lines that mean something (letters or digits, not just braces or blank lines) vote for where the
/// snippet moved to; then a line-by-line comparison near that place finds the first and last lines that are still
/// there, and the region between them, with the unmatched lines at either end, is what replaced the snippet.
/// </summary>
internal static class FixLocator
{
    /// <summary>Most lines of the region; a fix can add lines, but the region should stay a snippet.</summary>
    public const int MaxLines = 80;

    /// <summary>Lines that occur more often than this in the file (common statements) do not vote.</summary>
    private const int MaxOccurrences = 50;

    /// <returns>
    /// The region's first and last lines (1-based, inclusive) in <paramref name="current"/>, or null when nothing of
    /// the snippet is left in the file.
    /// </returns>
    public static (int Start, int End)? Locate(IReadOnlyList<string> before, int beforeStartLine, IReadOnlyList<string> current)
    {
        if (before.Count == 0 || current.Count == 0)
        {
            return null;
        }

        var beforeKeys = before.Select(Key).ToArray();
        var currentKeys = current.Select(Key).ToArray();

        var votes = Votes(beforeKeys, currentKeys);
        if (votes.Count == 0)
        {
            return null;
        }

        var wasAt = beforeStartLine - 1;
        var offset = votes
            .OrderByDescending(v => v.Value)
            .ThenBy(v => Math.Abs(v.Key - wasAt))
            .ThenBy(v => v.Key)
            .First().Key;

        // Compare the snippet with the lines near that place, allowing for lines the fix added or took out.
        var pad = Math.Max(before.Count, 10);
        var from = Math.Clamp(offset - pad, 0, current.Count - 1);
        var to = Math.Clamp(offset + before.Count - 1 + pad, from, current.Count - 1);
        var matches = LongestCommonLines(beforeKeys, currentKeys, from, to).Where(m => Significant(beforeKeys[m.Before])).ToList();
        if (matches.Count == 0)
        {
            return null;
        }

        var (firstBefore, firstCurrent) = matches[0];
        var (lastBefore, lastCurrent) = matches[^1];
        var start = Math.Max(0, firstCurrent - firstBefore);
        var end = Math.Min(current.Count - 1, lastCurrent + (before.Count - 1 - lastBefore));
        end = Math.Min(Math.Max(start, end), start + MaxLines - 1);
        return (start + 1, end + 1);
    }

    /// <summary>
    /// Each meaningful line of the snippet votes for every place it now stands at: the snippet moved by the offset most
    /// of its lines agree on. Returns the votes by offset.
    /// </summary>
    private static Dictionary<int, int> Votes(string[] beforeKeys, string[] currentKeys)
    {
        var positions = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var j = 0; j < currentKeys.Length; j++)
        {
            if (!Significant(currentKeys[j]))
            {
                continue;
            }

            if (!positions.TryGetValue(currentKeys[j], out var list))
            {
                list = [];
                positions.Add(currentKeys[j], list);
            }

            list.Add(j);
        }

        var votes = new Dictionary<int, int>();
        for (var i = 0; i < beforeKeys.Length; i++)
        {
            if (positions.TryGetValue(beforeKeys[i], out var at) && at.Count <= MaxOccurrences)
            {
                foreach (var j in at)
                {
                    votes[j - i] = votes.GetValueOrDefault(j - i) + 1;
                }
            }
        }

        return votes;
    }

    /// <summary>The pairs of equal lines (indexes in <paramref name="a"/> and <paramref name="b"/>) of a longest common
    /// subsequence of <paramref name="a"/> and <paramref name="b"/>[<paramref name="from"/>..<paramref name="to"/>].</summary>
    private static List<(int Before, int Current)> LongestCommonLines(string[] a, string[] b, int from, int to)
    {
        var n = a.Length;
        var m = to - from + 1;
        var lengths = new int[n + 1, m + 1];
        for (var i = n - 1; i >= 0; i--)
        {
            for (var j = m - 1; j >= 0; j--)
            {
                lengths[i, j] = string.Equals(a[i], b[from + j], StringComparison.Ordinal)
                    ? lengths[i + 1, j + 1] + 1
                    : Math.Max(lengths[i + 1, j], lengths[i, j + 1]);
            }
        }

        var pairs = new List<(int, int)>();
        for (int i = 0, j = 0; i < n && j < m;)
        {
            if (string.Equals(a[i], b[from + j], StringComparison.Ordinal))
            {
                pairs.Add((i, from + j));
                i++;
                j++;
            }
            else if (lengths[i + 1, j] >= lengths[i, j + 1])
            {
                i++;
            }
            else
            {
                j++;
            }
        }

        return pairs;
    }

    /// <summary>The line without its indentation, trailing spaces or runs of spaces: reformatting is not a change.</summary>
    internal static string Key(string line) => string.Join(' ', line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries));

    private static bool Significant(string key) => key.Any(char.IsLetterOrDigit);
}
