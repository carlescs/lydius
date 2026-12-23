using System.Text;
using System.Text.RegularExpressions;

namespace Lydius.Core.Analysis;

/// <summary>
/// The patterns of one <c>.gitignore</c> file, matched like git does: blank lines and <c>#</c> comments
/// are skipped, <c>!</c> negates, a trailing <c>/</c> matches directories only, a pattern with a
/// <c>/</c> (other than a trailing one) is relative to the file's directory, and one without matches
/// a name at any depth. <c>*</c>, <c>?</c>, <c>[...]</c> and <c>**</c> work as in git.
/// </summary>
/// <remarks>
/// Not supported: the global excludes file (<c>core.excludesFile</c>) and files that are tracked
/// although ignored. Both are rare in CI checkouts.
/// </remarks>
public sealed class GitIgnore
{
    private readonly List<Rule> rules;

    private GitIgnore(string baseDirectory, List<Rule> rules)
    {
        BaseDirectory = baseDirectory;
        this.rules = rules;
    }

    /// <summary>Directory the patterns are relative to, relative to the workspace root ("" for the root).</summary>
    public string BaseDirectory { get; }

    public bool IsEmpty => rules.Count == 0;

    /// <param name="baseDirectory">Directory holding the file, relative to the workspace root, forward slashes.</param>
    public static GitIgnore Parse(string baseDirectory, string content)
    {
        ArgumentNullException.ThrowIfNull(baseDirectory);
        ArgumentNullException.ThrowIfNull(content);

        var rules = new List<Rule>();
        foreach (var rawLine in content.Split('\n'))
        {
            if (Rule.TryParse(rawLine.TrimEnd('\r'), out var rule))
            {
                rules.Add(rule);
            }
        }

        return new GitIgnore(baseDirectory.Trim('/'), rules);
    }

    /// <summary>
    /// The verdict of the last pattern in this file that matches <paramref name="relativePath"/>:
    /// true (ignored), false (re-included by <c>!</c>) or null (no pattern matches).
    /// </summary>
    /// <param name="relativePath">Path relative to the workspace root, forward slashes.</param>
    public bool? Match(string relativePath, bool isDirectory)
    {
        string local;
        if (BaseDirectory.Length == 0)
        {
            local = relativePath;
        }
        else if (relativePath.StartsWith(BaseDirectory + "/", StringComparison.Ordinal))
        {
            local = relativePath[(BaseDirectory.Length + 1)..];
        }
        else
        {
            return null;
        }

        var name = local[(local.LastIndexOf('/') + 1)..];
        for (var i = rules.Count - 1; i >= 0; i--)
        {
            var rule = rules[i];
            if ((!rule.DirectoryOnly || isDirectory) && rule.Pattern.IsMatch(rule.Anchored ? local : name))
            {
                return !rule.Negated;
            }
        }

        return null;
    }

    private sealed record Rule(Regex Pattern, bool Negated, bool DirectoryOnly, bool Anchored)
    {
        public static bool TryParse(string line, out Rule rule)
        {
            rule = null!;
            var text = TrimTrailingSpaces(line);
            if (text.Length == 0 || text[0] == '#')
            {
                return false;
            }

            var negated = text[0] == '!';
            if (negated)
            {
                text = text[1..];
            }
            else if (text.StartsWith("\\!", StringComparison.Ordinal) || text.StartsWith("\\#", StringComparison.Ordinal))
            {
                text = text[1..];
            }

            var directoryOnly = text.EndsWith('/');
            text = text.TrimEnd('/');
            if (text.Length == 0)
            {
                return false;
            }

            var anchored = text.Contains('/', StringComparison.Ordinal);
            text = text.TrimStart('/');
            rule = new Rule(new Regex(ToRegex(text), RegexOptions.CultureInvariant), negated, directoryOnly, anchored);
            return true;
        }

        private static string TrimTrailingSpaces(string line)
        {
            var end = line.Length;
            while (end > 0 && line[end - 1] == ' ' && (end < 2 || line[end - 2] != '\\'))
            {
                end--;
            }

            return line[..end];
        }

        private static string ToRegex(string glob)
        {
            var regex = new StringBuilder("^");
            var i = 0;
            while (i < glob.Length)
            {
                var c = glob[i];
                var last = i; // the last character this step uses
                switch (c)
                {
                    case '*' when i + 1 < glob.Length && glob[i + 1] == '*':
                        last = AppendDoubleStar(regex, glob, i);
                        break;
                    case '*':
                        regex.Append("[^/]*");
                        break;
                    case '?':
                        regex.Append("[^/]");
                        break;
                    case '\\' when i + 1 < glob.Length:
                        last = i + 1;
                        regex.Append(Regex.Escape(glob[last].ToString()));
                        break;
                    case '[':
                        last = AppendCharacterClass(regex, glob, i);
                        break;
                    default:
                        regex.Append(Regex.Escape(c.ToString()));
                        break;
                }

                i = last + 1;
            }

            return regex.Append('$').ToString();
        }

        /// <summary>Appends the <c>**</c> at <paramref name="i"/>; returns the index of the last character it used.</summary>
        private static int AppendDoubleStar(StringBuilder regex, string glob, int i)
        {
            var atStart = i == 0 || glob[i - 1] == '/';
            var atEnd = i + 2 == glob.Length;
            var slashAfter = i + 2 < glob.Length && glob[i + 2] == '/';
            if (atStart && slashAfter)
            {
                regex.Append("(?:.*/)?"); // "**/": zero or more directories
                return i + 2;
            }

            // A trailing "/**" matches everything inside; "**" elsewhere behaves like "*".
            regex.Append(atStart && atEnd ? ".*" : "[^/]*");
            return i + 1;
        }

        /// <summary>Appends the <c>[...]</c> set that opens at <paramref name="i"/>; returns the index of its last character.</summary>
        private static int AppendCharacterClass(StringBuilder regex, string glob, int i)
        {
            var close = glob.IndexOf(']', i + 2);
            if (close < 0)
            {
                regex.Append("\\[");
                return i;
            }

            var set = glob[(i + 1)..close];
            if (set.StartsWith('!'))
            {
                set = "^" + set[1..];
            }

            regex.Append('[').Append(set.Replace("\\", "\\\\", StringComparison.Ordinal)).Append(']');
            return close;
        }
    }
}
