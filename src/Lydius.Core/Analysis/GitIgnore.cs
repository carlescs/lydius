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
            for (var i = 0; i < glob.Length; i++)
            {
                var c = glob[i];
                if (c == '*' && i + 1 < glob.Length && glob[i + 1] == '*')
                {
                    var atStart = i == 0 || glob[i - 1] == '/';
                    var atEnd = i + 2 == glob.Length;
                    var slashAfter = i + 2 < glob.Length && glob[i + 2] == '/';
                    if (atStart && slashAfter)
                    {
                        regex.Append("(?:.*/)?"); // "**/": zero or more directories
                        i += 2;
                        continue;
                    }

                    if (atStart && atEnd)
                    {
                        regex.Append(".*"); // trailing "/**": everything inside
                        i += 1;
                        continue;
                    }

                    // "**" elsewhere behaves like "*".
                    regex.Append("[^/]*");
                    i += 1;
                    continue;
                }

                switch (c)
                {
                    case '*':
                        regex.Append("[^/]*");
                        break;
                    case '?':
                        regex.Append("[^/]");
                        break;
                    case '\\' when i + 1 < glob.Length:
                        regex.Append(Regex.Escape(glob[++i].ToString()));
                        break;
                    case '[':
                        var close = glob.IndexOf(']', i + 2);
                        if (close < 0)
                        {
                            regex.Append("\\[");
                            break;
                        }

                        var set = glob[(i + 1)..close];
                        if (set.StartsWith('!'))
                        {
                            set = "^" + set[1..];
                        }

                        regex.Append('[').Append(set.Replace("\\", "\\\\", StringComparison.Ordinal)).Append(']');
                        i = close;
                        break;
                    default:
                        regex.Append(Regex.Escape(c.ToString()));
                        break;
                }
            }

            return regex.Append('$').ToString();
        }
    }
}
