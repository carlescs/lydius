using System.Globalization;
using System.Text.RegularExpressions;

namespace Lydius.Cli.Git;

/// <summary>Which lines changed since a commit, by file: what coverage on new code measures (ADR 0051).</summary>
/// <param name="Since">The commit the lines are new against: where the baseline's commit and the checkout meet.</param>
/// <param name="Lines">Added or changed lines in the working tree, by path relative to the scanned folder.</param>
internal sealed partial record ChangedLines(string Since, IReadOnlyDictionary<string, IReadOnlySet<int>> Lines)
{
    /// <summary>
    /// The lines that changed in the working tree since <paramref name="baselineCommit"/>, or since where it and
    /// <c>HEAD</c> meet when it is on another branch (a merge request's target moved on). Null with the reason when git
    /// cannot tell: not a checkout, or the commit is missing from a shallow clone.
    /// </summary>
    public static async Task<(ChangedLines? Changes, string? Problem)> ComputeAsync(string rootPath, string baselineCommit, CancellationToken ct)
    {
        if (await Revision.RunGitAsync(rootPath, ct, "rev-parse", "--verify", "--quiet", baselineCommit + "^{commit}") is not { } baseline)
        {
            return (null, $"the baseline's commit {Short(baselineCommit)} is not in this clone (fetch more history, e.g. fetch-depth: 0)");
        }

        var since = await Revision.RunGitAsync(rootPath, ct, "merge-base", baseline, "HEAD") ?? baseline;

        // Against the working tree: that is what the coverage reports measured. --relative keeps the paths (and the
        // diff) to the scanned folder when it is inside a bigger repository.
        var diff = await Revision.RunGitRawAsync(
            rootPath, ct, "-c", "core.quotePath=false", "diff", "--no-color", "--no-ext-diff", "--no-prefix", "--relative", "-U0", since, "--");
        return diff is null
            ? (null, "git could not compare the checkout with the baseline's commit")
            : (new ChangedLines(since, Parse(diff)), null);
    }

    /// <summary>The added lines of each file in a <c>git diff -U0 --no-prefix</c>; deleted files are left out.</summary>
    internal static Dictionary<string, IReadOnlySet<int>> Parse(string diff)
    {
        var reader = new DiffReader();
        foreach (var raw in diff.Split('\n'))
        {
            reader.Read(raw.TrimEnd('\r'));
        }

        return reader.Files.Where(f => f.Value.Count > 0).ToDictionary(f => f.Key, IReadOnlySet<int> (f) => f.Value, StringComparer.Ordinal);
    }

    private sealed class DiffReader
    {
        private HashSet<int>? current;
        private int oldLeft;
        private int newLeft;
        private int newLine;

        public Dictionary<string, HashSet<int>> Files { get; } = new(StringComparer.Ordinal);

        public void Read(string line)
        {
            if (oldLeft > 0 || newLeft > 0)
            {
                ReadHunkLine(line);
            }
            else if (line.StartsWith("+++ ", StringComparison.Ordinal))
            {
                StartFile(Unquote(line[4..].TrimEnd('\t')));
            }
            else if (HunkHeader().Match(line) is { Success: true } header)
            {
                oldLeft = Count(header.Groups["oldCount"]);
                newLine = int.Parse(header.Groups["newStart"].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);
                newLeft = Count(header.Groups["newCount"]);
            }
        }

        /// <summary>Inside a hunk: its header says how many lines follow, so content starting with "+++" is still content.</summary>
        private void ReadHunkLine(string line)
        {
            if (line.StartsWith('+') && newLeft > 0)
            {
                current?.Add(newLine++);
                newLeft--;
            }
            else if (line.StartsWith('-') && oldLeft > 0)
            {
                oldLeft--;
            }
            else if (line.StartsWith(' '))
            {
                oldLeft--;
                newLeft--;
                newLine++;
            }
        }

        private void StartFile(string path)
        {
            if (path == "/dev/null")
            {
                current = null;
                return;
            }

            current = [];
            Files[path] = current;
        }
    }

    private static int Count(Group group) =>
        group.Success ? int.Parse(group.ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture) : 1;

    /// <summary>Git quotes paths with tabs, newlines, quotes or backslashes: <c>"a\tb.cs"</c>.</summary>
    private static string Unquote(string path) =>
        path.Length >= 2 && path[0] == '"' && path[^1] == '"' ? Regex.Unescape(path[1..^1]) : path;

    private static string Short(string sha) => sha.Length > 7 ? sha[..7] : sha;

    [GeneratedRegex(@"^@@ -\d+(?:,(?<oldCount>\d+))? \+(?<newStart>\d+)(?:,(?<newCount>\d+))? @@")]
    private static partial Regex HunkHeader();
}
