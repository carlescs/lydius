using System.Globalization;

namespace Lydius.Core.Analysis;

/// <summary>What <see cref="RegexLint"/> can find in a pattern.</summary>
public enum RegexIssue
{
    /// <summary>The pattern does not compile: unbalanced parentheses, a range the wrong way round…</summary>
    Invalid,

    /// <summary><c>[]</c>, which matches nothing (JavaScript).</summary>
    EmptyClass,

    /// <summary><c>(a||b)</c>.</summary>
    EmptyAlternative,

    /// <summary><c>()</c>.</summary>
    EmptyGroup,

    /// <summary>A raw or escaped control character, such as <c>\x01</c>, outside of a class (where it is on purpose: <c>[\x00-\x1f]</c>).</summary>
    ControlCharacter,

    /// <summary><c>[aba]</c>.</summary>
    DuplicateInClass,

    /// <summary><c>[a]</c>.</summary>
    SingleCharacterClass,

    /// <summary><c>a|b|c</c>, which is <c>[abc]</c>.</summary>
    SingleCharacterAlternatives,

    /// <summary>Two or more spaces in a row.</summary>
    RepeatedSpaces,

    /// <summary><c>^a|b|c$</c>: the anchors belong to the first and last alternative only.</summary>
    MixedAnchors,

    /// <summary><c>(a*)*</c>: the repeated part can match nothing.</summary>
    RepeatsNothing,

    /// <summary><c>a+?</c> at the end, which always matches as little as it can.</summary>
    UselessLazyQuantifier,

    /// <summary><c>[0-9]</c>, <c>{0,1}</c>…, which have a shorter form.</summary>
    VerboseSyntax,

    /// <summary>A character made of several code points in a class, which matches its parts.</summary>
    CombinedCharacterInClass,
}

/// <summary>A problem in a pattern and the part of it that has it.</summary>
public sealed record RegexProblem(RegexIssue Issue, string Text);

/// <summary>
/// Reads the syntax that .NET, Java and JavaScript regular expressions share and finds mistakes in it (ADR 0079). What it
/// does not know (set operations in classes, conditionals) is left alone rather than reported.
/// </summary>
public static class RegexLint
{
    /// <summary>The problems of a pattern, in order; each kind may appear more than once.</summary>
    /// <param name="pattern">The pattern, without delimiters or flags.</param>
    /// <param name="emptyClasses">Whether <c>[]</c> is a class (JavaScript) rather than a class starting with <c>]</c>.</param>
    public static IReadOnlyList<RegexProblem> Check(string pattern, bool emptyClasses = false)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        var reader = new Reader(pattern, emptyClasses);
        try
        {
            reader.ReadPattern();
        }
        catch (FormatException error)
        {
            return error is UnknownSyntaxException ? [] : [new RegexProblem(RegexIssue.Invalid, error.Message)];
        }

        return reader.Problems;
    }

    /// <summary>
    /// How hard a pattern is to read: one point for each group with alternatives, quantifier, lookaround and class, and one
    /// more for each level it is nested in. 0 when it cannot be read.
    /// </summary>
    public static int Complexity(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        var reader = new Reader(pattern, emptyClasses: true);
        try
        {
            reader.ReadPattern();
            return reader.Complexity;
        }
        catch (FormatException)
        {
            return 0;
        }
    }

    /// <summary>The number of capturing groups and the names of the named ones; null when the pattern cannot be read.</summary>
    public static (int Count, IReadOnlyList<string> Names)? Groups(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        var reader = new Reader(pattern, emptyClasses: true);
        try
        {
            reader.ReadPattern();
            return (reader.GroupCount, reader.GroupNames);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>Syntax the reader does not know: not a mistake.</summary>
    private sealed class UnknownSyntaxException : FormatException;

    /// <summary>What was read: whether it can match nothing, and whether it is one literal character.</summary>
    private readonly record struct Part(bool CanBeEmpty, bool IsCharacter = false, bool IsAnchor = false, char Anchor = '\0');

    private sealed class Reader(string p, bool emptyClasses)
    {
        private int i;
        private int depth;

        public List<RegexProblem> Problems { get; } = [];

        public List<string> GroupNames { get; } = [];

        public int GroupCount { get; private set; }

        public int Complexity { get; private set; }

        public void ReadPattern()
        {
            Alternatives(isTopLevel: true, start: 0);
            if (i < p.Length)
            {
                throw new FormatException("a closing parenthesis without its opening one");
            }
        }

        /// <summary>Reads up to a closing parenthesis or the end; returns whether it can match nothing.</summary>
        private bool Alternatives(bool isTopLevel, int start)
        {
            var alternatives = new List<List<Part>>();
            var spans = new List<string>();
            while (true)
            {
                var begin = i;
                alternatives.Add(Sequence());
                spans.Add(p[begin..i]);
                if (i >= p.Length || p[i] != '|')
                {
                    break;
                }

                i++;
            }

            if (alternatives.Count > 1)
            {
                Complexity += 1 + depth;
                CheckAlternatives(alternatives, spans, isTopLevel, p[start..i]);
            }

            return alternatives.Exists(a => a.TrueForAll(part => part.CanBeEmpty));
        }

        private void CheckAlternatives(List<List<Part>> alternatives, List<string> spans, bool isTopLevel, string text)
        {
            // (a|b|) and (|a) are a common way to write "optional", so only an empty one in the middle or a pair is a slip.
            if (spans.Skip(1).SkipLast(1).Any(s => s.Length == 0) || isTopLevel && (spans[0].Length == 0 || spans[^1].Length == 0))
            {
                Problems.Add(new RegexProblem(RegexIssue.EmptyAlternative, text));
            }
            else if (alternatives.TrueForAll(a => a is [{ IsCharacter: true }]))
            {
                Problems.Add(new RegexProblem(RegexIssue.SingleCharacterAlternatives, text));
            }

            if (isTopLevel && alternatives[0] is [{ Anchor: '^' }, _, ..] != alternatives[^1] is [_, .., { Anchor: '$' }])
            {
                return;
            }

            if (isTopLevel && alternatives.Count > 2 && alternatives[0] is [{ Anchor: '^' }, _, ..] && alternatives[0][^1].Anchor != '$' && alternatives[^1][0].Anchor != '^'
                && alternatives.Skip(1).SkipLast(1).All(a => !a.Exists(part => part.IsAnchor)))
            {
                Problems.Add(new RegexProblem(RegexIssue.MixedAnchors, text));
            }
        }

        private List<Part> Sequence()
        {
            var parts = new List<Part>();
            while (i < p.Length && p[i] is not ('|' or ')'))
            {
                var start = i;
                var spaces = p.AsSpan(i).IndexOfAnyExcept(' ');
                if ((spaces < 0 ? p.Length - i : spaces) >= 2)
                {
                    Problems.Add(new RegexProblem(RegexIssue.RepeatedSpaces, p[i..(i + (spaces < 0 ? p.Length - i : spaces))]));
                    i += (spaces < 0 ? p.Length - i : spaces) - 1;
                    parts.Add(new Part(CanBeEmpty: false));
                }

                if (Atom() is not { } atom)
                {
                    continue;
                }

                parts.Add(Quantified(atom, start));
            }

            return parts;
        }

        /// <summary>Reads what may be repeated; null for inline options and comments, which match nothing.</summary>
        private Part? Atom()
        {
            switch (p[i])
            {
                case '(':
                    return Group();
                case '[':
                    return Class();
                case '\\':
                    return Escape();
                case '^' or '$':
                    return new Part(CanBeEmpty: true, IsAnchor: true, Anchor: p[i++]);
                case '*' or '+' or '?':
                    throw new FormatException($"nothing to repeat before {p[i]}");
                case '.':
                    i++;
                    return new Part(CanBeEmpty: false);
                case < ' ':
                    if (p[i] is not ('\t' or '\n' or '\r'))
                    {
                        Problems.Add(new RegexProblem(RegexIssue.ControlCharacter, $"\\x{(int)p[i]:x2}"));
                    }

                    i++;
                    return new Part(CanBeEmpty: false);
                default:
                    i++;
                    return new Part(CanBeEmpty: false, IsCharacter: true);
            }
        }

        private Part? Group()
        {
            var start = i++;
            var prefix = Prefix();
            if (prefix == GroupPrefix.Options)
            {
                return null;
            }

            var isLookaround = prefix == GroupPrefix.Lookaround;
            var bodyStart = i;
            depth++;
            Complexity += isLookaround ? depth : 0;
            var canBeEmpty = Alternatives(isTopLevel: false, bodyStart);
            depth--;
            if (i >= p.Length)
            {
                throw new FormatException("an opening parenthesis without its closing one");
            }

            if (i == bodyStart)
            {
                Problems.Add(new RegexProblem(RegexIssue.EmptyGroup, p[start..(i + 1)]));
            }

            i++;
            return new Part(canBeEmpty || isLookaround, IsAnchor: isLookaround);
        }

        /// <summary>Reads what follows an opening parenthesis: <c>?:</c>, <c>?=</c>, a name, options, or nothing.</summary>
        private GroupPrefix Prefix()
        {
            if (i >= p.Length || p[i] != '?')
            {
                GroupCount++;
                return GroupPrefix.None;
            }

            var kind = p[Math.Min(i + 1, p.Length - 1)];
            switch (kind)
            {
                case '#' or '(':
                    throw new UnknownSyntaxException();
                case ':' or '>':
                    i += 2;
                    return GroupPrefix.None;
                case '=' or '!':
                    i += 2;
                    return GroupPrefix.Lookaround;
                case '<' when i + 2 < p.Length && p[i + 2] is '=' or '!':
                    i += 3;
                    return GroupPrefix.Lookaround;
                case '<' or '\'':
                    GroupName(kind == '<' ? '>' : '\'');
                    return GroupPrefix.None;
                default:
                    return InlineOptions();
            }
        }

        private void GroupName(char close)
        {
            var end = p.IndexOf(close, i + 2);
            if (end < 0)
            {
                throw new FormatException("a group name without its end");
            }

            if (p[(i + 2)..end].Contains('-', StringComparison.Ordinal))
            {
                throw new UnknownSyntaxException(); // .NET's balancing groups
            }

            GroupNames.Add(p[(i + 2)..end]);
            GroupCount++;
            i = end + 1;
        }

        /// <summary>Reads <c>(?i)</c>, which is no group, or the start of <c>(?i:…)</c>, which is one.</summary>
        private GroupPrefix InlineOptions()
        {
            i++;
            while (i < p.Length && (char.IsAsciiLetter(p[i]) || p[i] is '-' or '^'))
            {
                i++;
            }

            if (i >= p.Length || p[i] is not (':' or ')'))
            {
                throw new UnknownSyntaxException();
            }

            return p[i++] == ')' ? GroupPrefix.Options : GroupPrefix.None;
        }

        private Part Quantified(Part atom, int start)
        {
            if (i >= p.Length || Quantifier() is not { } quantifier)
            {
                return atom;
            }

            var (min, max, text) = quantifier;
            if (max < min)
            {
                throw new FormatException($"the counts of {text} are the wrong way round");
            }

            Complexity += 1 + depth;
            var whole = p[start..i];
            if (IsVerbose(min, max, text))
            {
                Problems.Add(new RegexProblem(RegexIssue.VerboseSyntax, text));
            }

            if (atom.CanBeEmpty && !atom.IsAnchor && max is null)
            {
                Problems.Add(new RegexProblem(RegexIssue.RepeatsNothing, whole));
            }

            if (i < p.Length && p[i] is '?' or '+')
            {
                var isLazy = p[i++] == '?';
                if (isLazy && i == p.Length && min != max)
                {
                    Problems.Add(new RegexProblem(RegexIssue.UselessLazyQuantifier, whole + "?"));
                }
            }

            return new Part(min == 0 || atom.CanBeEmpty);
        }

        private static bool IsVerbose(int min, int? max, string quantifier) =>
            quantifier is "{0,1}" or "{0,}" or "{1,}" or "{1}" || quantifier.Length > 2 && min == max && quantifier.Contains(',', StringComparison.Ordinal);

        private (int Min, int? Max, string Text)? Quantifier()
        {
            switch (p[i])
            {
                case '*':
                    i++;
                    return (0, null, "*");
                case '+':
                    i++;
                    return (1, null, "+");
                case '?':
                    i++;
                    return (0, 1, "?");
                case '{':
                    return Counts();
                default:
                    return null;
            }
        }

        /// <summary>Reads <c>{2}</c>, <c>{2,}</c> or <c>{2,5}</c>; null for a literal brace.</summary>
        private (int Min, int? Max, string Text)? Counts()
        {
            var end = p.IndexOf('}', i);
            if (end < 0)
            {
                return null;
            }

            var counts = p[(i + 1)..end].Split(',');
            if (counts.Length > 2 || !int.TryParse(counts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var min))
            {
                return null;
            }

            int? max = min;
            if (counts.Length == 2)
            {
                max = null;
                if (counts[1].Length > 0)
                {
                    if (!int.TryParse(counts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var most))
                    {
                        return null;
                    }

                    max = most;
                }
            }

            var text = p[i..(end + 1)];
            i = end + 1;
            return (min, max, text);
        }

        private Part Escape()
        {
            if (i + 1 >= p.Length)
            {
                throw new FormatException("a backslash at the end");
            }

            var c = p[i + 1];
            switch (c)
            {
                case 'Q':
                    throw new UnknownSyntaxException(); // Java's quoted text
                case 'b' or 'B' or 'A' or 'Z' or 'z' or 'G':
                    i += 2;
                    return new Part(CanBeEmpty: true, IsAnchor: true);
                case 'k' when i + 2 < p.Length && p[i + 2] == '<':
                    i = p.IndexOf('>', i) is var end and >= 0 ? end + 1 : throw new FormatException("a group name without its end");
                    return new Part(CanBeEmpty: true, IsAnchor: true);
                case >= '1' and <= '9':
                    i += 2;
                    return new Part(CanBeEmpty: true, IsAnchor: true); // what the group matched, perhaps nothing
                default:
                    var start = i;
                    var code = CodePoint();
                    CheckControlCharacter(code, p[start..i]);
                    return new Part(CanBeEmpty: false);
            }
        }

        private void CheckControlCharacter(int? code, string text)
        {
            if (code is >= 1 and < 32 && text.Length > 2)
            {
                Problems.Add(new RegexProblem(RegexIssue.ControlCharacter, text));
            }
        }

        /// <summary>Reads an escape; returns the character it stands for, or null for a category such as <c>\d</c>.</summary>
        private int? CodePoint()
        {
            var c = p[i + 1];
            i += 2;
            switch (c)
            {
                case 'x' or 'u' when i < p.Length && p[i] == '{':
                    return BracedCodePoint();
                case 'x' or 'u':
                    return HexCodePoint(c == 'x' ? 2 : 4) ?? c;
                case 'p' or 'P' when i < p.Length && p[i] == '{':
                    i = p.IndexOf('}', i) is var close and >= 0 ? close + 1 : throw new FormatException("a brace without its end");
                    return null;
                case 'c' when i < p.Length:
                    i++;
                    return null;
                case 'n':
                    return '\n';
                case 't':
                    return '\t';
                case 'r':
                    return '\r';
                case 'f':
                    return '\f';
                case 'v':
                    return '\v';
                case '0':
                    return 0;
                default:
                    return char.IsAsciiLetterOrDigit(c) ? null : c;
            }
        }

        private int? BracedCodePoint()
        {
            var end = p.IndexOf('}', i);
            if (end < 0)
            {
                throw new FormatException("a brace without its end");
            }

            var braced = p[(i + 1)..end];
            i = end + 1;
            return int.TryParse(braced, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value) ? value : null;
        }

        private int? HexCodePoint(int length)
        {
            if (i + length > p.Length || !int.TryParse(p.AsSpan(i, length), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var hex))
            {
                return null;
            }

            i += length;
            return hex;
        }

        private Part Class()
        {
            var start = i++;
            var negated = i < p.Length && p[i] == '^';
            if (negated)
            {
                i++;
            }

            var items = new List<(int Low, int High)>();
            var categories = new List<string>();
            var isFirst = true;
            while (true)
            {
                if (i >= p.Length)
                {
                    throw new FormatException("a character class without its end");
                }

                if (p[i] == ']' && (emptyClasses || !isFirst))
                {
                    break;
                }

                isFirst = false;
                if (p[i] == '[' && !emptyClasses || p.AsSpan(i).StartsWith("&&", StringComparison.Ordinal))
                {
                    throw new UnknownSyntaxException(); // set operations, [[:alpha:]] or .NET's subtraction
                }

                ClassItem(items, categories);
            }

            i++;
            CheckClass(p[start..i], negated, items, categories);
            return new Part(CanBeEmpty: false);
        }

        /// <summary>Reads a character, a range or a category of a class.</summary>
        private void ClassItem(List<(int Low, int High)> items, List<string> categories)
        {
            var start = i;
            if (ClassCharacter() is not { } low)
            {
                categories.Add(p[start..i]);
                return;
            }

            if (i + 1 >= p.Length || p[i] != '-' || p[i + 1] == ']')
            {
                items.Add((low, low));
                return;
            }

            if (p[i + 1] == '[')
            {
                throw new UnknownSyntaxException();
            }

            i++;
            if (ClassCharacter() is not { } high)
            {
                return; // [a-\d]
            }

            if (high < low)
            {
                throw new FormatException($"the range {p[start..i]} is the wrong way round");
            }

            items.Add((low, high));
        }

        private void CheckClass(string text, bool negated, List<(int Low, int High)> items, List<string> categories)
        {
            Complexity += items.Count + categories.Count > 1 ? 1 : 0;
            if (items.Count + categories.Count == 0)
            {
                if (!negated)
                {
                    Problems.Add(new RegexProblem(RegexIssue.EmptyClass, text));
                }

                return;
            }

            if (items.Exists(item => IsCombining(item.Low)) || text.Contains('\u200d', StringComparison.Ordinal))
            {
                Problems.Add(new RegexProblem(RegexIssue.CombinedCharacterInClass, text));
                return;
            }

            if (HasDuplicate(items, categories))
            {
                Problems.Add(new RegexProblem(RegexIssue.DuplicateInClass, text));
            }
            else if (text is "[0-9]" or "[^0-9]" or "[a-zA-Z0-9_]" or "[A-Za-z0-9_]" or "[^a-zA-Z0-9_]" or "[^A-Za-z0-9_]")
            {
                Problems.Add(new RegexProblem(RegexIssue.VerboseSyntax, text));
            }
            else if (!negated && IsSingle(items, categories))
            {
                // [.] and [ ] are often clearer than \. and a bare space.
                Problems.Add(new RegexProblem(RegexIssue.SingleCharacterClass, text));
            }
        }

        private static bool HasDuplicate(List<(int Low, int High)> items, List<string> categories)
        {
            var ordered = items.OrderBy(item => item.Low).ToList();
            return ordered.Zip(ordered.Skip(1)).Any(pair => pair.Second.Low <= pair.First.High) || categories.Distinct(StringComparer.Ordinal).Count() < categories.Count
                || categories.Contains(@"\w") && items.Exists(item => IsWord(item.Low) && IsWord(item.High) && item.Low < 128)
                || categories.Contains(@"\d") && items.Exists(item => item is { Low: >= '0', High: <= '9' });
        }

        private static bool IsSingle(List<(int Low, int High)> items, List<string> categories) =>
            categories.Count == 0 && items is [var only] && only.Low == only.High && only.Low is not ' ' && !IsMeta((char)only.Low)
            || items.Count == 0 && categories.Count == 1;

        private static bool IsMeta(char c) => c is '.' or '*' or '+' or '?' or '(' or ')' or '[' or ']' or '{' or '}' or '|' or '^' or '$' or '\\' or '/' or '#' or '-';

        private static bool IsWord(int c) => c < 128 && (char.IsAsciiLetterOrDigit((char)c) || c == '_');

        private static bool IsCombining(int c) =>
            c is >= 0x300 and <= 0x36f or >= 0xfe00 and <= 0xfe0f or >= 0x1f3fb and <= 0x1f3ff;

        /// <summary>Reads one character of a class; null for a category such as <c>\d</c>.</summary>
        private int? ClassCharacter()
        {
            if (p[i] == '\\')
            {
                if (i + 1 >= p.Length)
                {
                    throw new FormatException("a character class without its end");
                }

                if (p[i + 1] == 'b')
                {
                    i += 2;
                    return '\b';
                }

                return CodePoint();
            }

            var isPair = char.IsHighSurrogate(p[i]) && i + 1 < p.Length && char.IsLowSurrogate(p[i + 1]);
            var c = isPair ? char.ConvertToUtf32(p[i], p[i + 1]) : p[i];
            i += isPair ? 2 : 1;
            return c;
        }
    }

    /// <summary>What an opening parenthesis starts: a group, a lookaround, or only options such as <c>(?i)</c>.</summary>
    private enum GroupPrefix
    {
        None,
        Lookaround,
        Options,
    }
}
