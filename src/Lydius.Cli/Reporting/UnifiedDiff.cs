using System.Globalization;
using System.Text.RegularExpressions;

namespace Lydius.Cli.Reporting;

/// <summary>Reads unified diffs (as code hosts return them per file) for the lines a change added.</summary>
internal static partial class UnifiedDiff
{
    /// <summary>Line numbers, in the new version of the file, of the lines the diff adds.</summary>
    public static HashSet<int> AddedLines(string? diff)
    {
        var added = new HashSet<int>();
        if (string.IsNullOrEmpty(diff))
        {
            return added;
        }

        var newLine = 0;
        var inHunk = false;
        foreach (var line in diff.Split('\n'))
        {
            if (HunkHeader().Match(line) is { Success: true } header)
            {
                newLine = int.Parse(header.Groups["start"].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);
                inHunk = true;
                continue;
            }

            if (!inHunk || line.Length == 0)
            {
                continue;
            }

            switch (line[0])
            {
                case '+':
                    added.Add(newLine++);
                    break;
                case ' ':
                    newLine++;
                    break;
                case '-' or '\\': // removed line, or "\ No newline at end of file"
                    break;
                default:
                    inHunk = false;
                    break;
            }
        }

        return added;
    }

    [GeneratedRegex(@"^@@ -\d+(?:,\d+)? \+(?<start>\d+)(?:,\d+)? @@")]
    private static partial Regex HunkHeader();
}
