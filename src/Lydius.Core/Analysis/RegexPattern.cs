namespace Lydius.Core.Analysis;

/// <summary>
/// A small reading of regex syntax (.NET and JavaScript), enough to find nested quantifiers: a group repeated without bound
/// (<c>*</c>, <c>+</c>, <c>{n,}</c>) whose body also repeats without bound and has no required plain atom (or literal character) to
/// separate the repetitions. <c>(\w+\s?)*</c> and <c>(a+)+</c> are reported; <c>([a-z]+\.)+</c> is not, since
/// the required dot splits the input in one way only. Overlapping alternations such as <c>(a|aa)+</c> are not detected.
/// </summary>
public static class RegexPattern
{
    /// <returns>The repeated group's text, or null when no nested quantifier was found.</returns>
    public static string? NestedQuantifier(string pattern)
    {
        try
        {
            var position = 0;
            return Sequence(pattern, ref position, out _, out _);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>
    /// Reads alternatives up to a closing parenthesis. <paramref name="unbounded"/>: some atom repeats without bound.
    /// <paramref name="separated"/>: every alternative has a required plain atom.
    /// </summary>
    private static string? Sequence(string p, ref int i, out bool unbounded, out bool separated)
    {
        unbounded = false;
        separated = true;
        var alternativeSeparated = false;
        var anchored = false;
        var atoms = new List<(Atom Atom, int Min, int? Max, string Text)>();
        string? found = null;

        while (i < p.Length && p[i] != ')')
        {
            if (p[i] == '|')
            {
                separated &= alternativeSeparated || LiteralSeparates(atoms, anchored);
                alternativeSeparated = false;
                anchored = false;
                atoms.Clear();
                i++;
                continue;
            }

            var start = i;
            if (ReadAtom(p, ref i, ref found) is not { } atom)
            {
                continue; // inline options, no body
            }

            var group = p[start..i];
            var (min, max) = Quantifier(p, ref i);
            found ??= NestedQuantifier(atom, max, group);
            if (atom.ZeroWidth)
            {
                anchored = true;
                continue;
            }

            unbounded |= max is null || atom.InnerUnbounded;
            alternativeSeparated |= IsRequired(atom, min, max);
            atoms.Add((atom, min, max, group));
        }

        separated &= alternativeSeparated || LiteralSeparates(atoms, anchored);
        return found;
    }

    /// <summary>
    /// A required literal character that none of the other repeating atoms can match: <c>_</c> in <c>(_+\d+)*</c>
    /// starts each repetition, so the input splits in one way only. <c>(a+)+</c> and <c>(_+\w+)*</c> are not separated.
    /// </summary>
    private static bool LiteralSeparates(List<(Atom Atom, int Min, int? Max, string Text)> atoms, bool anchored)
    {
        if (atoms.Count == 0 && anchored)
        {
            return true; // only an anchor, as in (\n|$): it matches nothing
        }

        var repeating = atoms.Where(a => a.Max is null || a.Atom.InnerUnbounded).ToList();
        return atoms.Any(a => a.Atom.Literal && a.Min >= 1
            && repeating.Any(r => r.Text != a.Text)
            && repeating.Where(r => r.Text != a.Text).All(r => !r.Atom.IsGroup && CannotMatch(r.Text, LiteralChar(a.Text))));
    }

    private static char LiteralChar(string text) => text[0] == '\\' ? text[1] : text[0];

    /// <summary>Whether a character, an escape such as <c>\d</c> or a simple class such as <c>[0-9a-f]</c> cannot match <paramref name="c"/>; false when unsure.</summary>
    private static bool CannotMatch(string atom, char c)
    {
        if (atom.Length == 1 || atom.Length == 2 && atom[0] == '\\' && !char.IsLetterOrDigit(atom[1]))
        {
            return atom[^1] != c && atom != ".";
        }

        if (atom == @"\d")
        {
            return !char.IsAsciiDigit(c);
        }

        if (atom.Length < 3 || atom[0] != '[' || atom[1] == '^')
        {
            return false;
        }

        return !ClassMatches(atom[1..^1], c);
    }

    /// <summary>Whether the body of a class (<c>0-9a-f</c>) may match <paramref name="c"/>; true when unsure.</summary>
    private static bool ClassMatches(string body, char c)
    {
        var k = 0;
        while (k < body.Length)
        {
            if (body[k] == '\\' && k + 1 < body.Length)
            {
                if (EscapeMatches(body[k + 1], c))
                {
                    return true;
                }

                k += 2;
            }
            else if (k + 2 < body.Length && body[k + 1] == '-' && body[k + 2] != '\\')
            {
                if (c >= body[k] && c <= body[k + 2])
                {
                    return true;
                }

                k += 3;
            }
            else if (body[k] == c)
            {
                return true;
            }
            else
            {
                k++;
            }
        }

        return false;
    }

    /// <summary><c>\d</c> holding a digit, a letter escape such as <c>\w</c> that may hold anything, or the escaped character itself.</summary>
    private static bool EscapeMatches(char escape, char c) =>
        escape == 'd' ? char.IsAsciiDigit(c) : char.IsLetterOrDigit(escape) || escape == c;

    /// <summary>An atom of a pattern: a group (with what its body says), a class, an escape, an anchor or a character.</summary>
    private readonly record struct Atom(bool IsGroup = false, bool ZeroWidth = false, bool InnerUnbounded = false, bool InnerSeparated = false, bool Literal = false);

    /// <summary>A group repeated without bound around a body that repeats without bound and is not separated: <c>(a+)+</c>.</summary>
    private static string? NestedQuantifier(Atom atom, int? max, string group) =>
        atom.IsGroup && !atom.ZeroWidth && max is null && atom.InnerUnbounded && !atom.InnerSeparated ? group : null;

    /// <summary>A plain atom that must appear a fixed number of times, or a required group that is itself separated.</summary>
    private static bool IsRequired(Atom atom, int min, int? max) =>
        min >= 1 && (atom.IsGroup ? atom.InnerSeparated : max == min);

    /// <summary>Reads the atom at <paramref name="i"/>; null for inline options such as <c>(?i)</c>, which match nothing.</summary>
    private static Atom? ReadAtom(string p, ref int i, ref string? found)
    {
        switch (p[i])
        {
            case '(':
                return ReadGroup(p, ref i, ref found);
            case '[':
                i = ClassEnd(p, i);
                return new Atom();
            case '\\':
                var literal = i + 1 < p.Length && !char.IsLetterOrDigit(p[i + 1]);
                return new Atom(ZeroWidth: ReadEscape(p, ref i), Literal: literal);
            case '^' or '$':
                i++;
                return new Atom(ZeroWidth: true);
            default:
                return new Atom(Literal: p[i++] != '.');
        }
    }

    private static Atom? ReadGroup(string p, ref int i, ref string? found)
    {
        i++;
        var zeroWidth = false;
        if (i < p.Length && p[i] == '?' && !SkipGroupPrefix(p, ref i, out zeroWidth))
        {
            return null;
        }

        var innerUnbounded = false;
        var innerSeparated = false;
        found ??= Sequence(p, ref i, out innerUnbounded, out innerSeparated);
        if (i >= p.Length)
        {
            throw new FormatException();
        }

        i++; // ')'
        return new Atom(IsGroup: true, zeroWidth, innerUnbounded, innerSeparated);
    }

    /// <summary>
    /// Skips the <c>?…</c> after a group's parenthesis: (?:…), (?&lt;name&gt;…), (?'name'…), lookarounds (?=…) (?!…)
    /// (?&lt;=…) (?&lt;!…), inline options (?i) and (?i:…). Returns false for inline options without a body.
    /// </summary>
    private static bool SkipGroupPrefix(string p, ref int i, out bool zeroWidth)
    {
        zeroWidth = IsLookaround(p, i);
        if (i + 1 < p.Length && p[i + 1] is '<' or '\'' && !zeroWidth)
        {
            var close = p[i + 1] == '<' ? '>' : '\'';
            i = p.IndexOf(close, i + 2);
            if (i < 0)
            {
                throw new FormatException();
            }
        }

        while (i < p.Length && !EndsGroupPrefix(p[i]))
        {
            i++;
        }

        var hasBody = i >= p.Length || p[i] != ')';
        i++;
        return hasBody;
    }

    /// <summary>Whether the <c>?</c> at <paramref name="i"/> starts a lookahead or lookbehind.</summary>
    private static bool IsLookaround(string p, int i) =>
        i + 1 < p.Length && (p[i + 1] is '=' or '!' || (p[i + 1] == '<' && i + 2 < p.Length && p[i + 2] is '=' or '!'));

    private static bool EndsGroupPrefix(char c) => c is ':' or ')' or '=' or '!' or '>' or '\'';

    /// <summary>Reads the escape at <paramref name="i"/>; returns whether it is an anchor (zero width).</summary>
    private static bool ReadEscape(string p, ref int i)
    {
        if (i + 1 >= p.Length)
        {
            throw new FormatException();
        }

        var zeroWidth = p[i + 1] is 'b' or 'B' or 'A' or 'z' or 'Z' or 'G';
        if (p[i + 1] is 'p' or 'P' && i + 2 < p.Length && p[i + 2] == '{')
        {
            // \p{L}: a category
            i = p.IndexOf('}', i) is var close and >= 0 ? close + 1 : throw new FormatException();
        }
        else
        {
            i += 2;
        }

        return zeroWidth;
    }

    /// <summary>Reads a quantifier after an atom: (min, max), max null for unbounded. (1, 1) when there is none.</summary>
    private static (int Min, int? Max) Quantifier(string p, ref int i)
    {
        if (i >= p.Length)
        {
            return (1, 1);
        }

        (int, int?) result;
        switch (p[i])
        {
            case '*':
                result = (0, null);
                i++;
                break;
            case '+':
                result = (1, null);
                i++;
                break;
            case '?':
                result = (0, 1);
                i++;
                break;
            case '{' when p.IndexOf('}', i) is var end and > 0 && TryRange(p[(i + 1)..end], out var range):
                result = range;
                i = end + 1;
                break;
            default:
                return (1, 1);
        }

        if (i < p.Length && p[i] is '?' or '+')
        {
            i++; // lazy (or possessive in other dialects): same backtracking in .NET
        }

        return result;
    }

    private static bool TryRange(string text, out (int, int?) range)
    {
        range = default;
        var parts = text.Split(',');
        if (parts.Length > 2 || !int.TryParse(parts[0], out var min))
        {
            return false;
        }

        if (parts.Length == 1)
        {
            range = (min, min);
            return true;
        }

        if (parts[1].Length == 0)
        {
            range = (min, null);
            return true;
        }

        if (!int.TryParse(parts[1], out var max))
        {
            return false;
        }

        range = (min, max);
        return true;
    }

    private static int ClassEnd(string p, int i)
    {
        i++;
        if (i < p.Length && p[i] == '^')
        {
            i++;
        }

        if (i < p.Length && p[i] == ']')
        {
            i++; // a leading ] is literal
        }

        while (i < p.Length && p[i] != ']')
        {
            i += p[i] == '\\' ? 2 : 1;
        }

        if (i >= p.Length)
        {
            throw new FormatException();
        }

        return i + 1;
    }
}
