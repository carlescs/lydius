using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Regular expressions that can backtrack for a very long time, run without a match timeout:
/// <list type="bullet">
/// <item>patterns built from runtime values (see <see cref="StringFlow"/>) and not passed through <c>Regex.Escape</c>:
/// whoever controls the value writes the pattern;</item>
/// <item>constant patterns with a nested quantifier, such as <c>(a+)+</c> or <c>^(\w+\s?)*$</c> (see <see cref="RegexPattern"/>).</item>
/// </list>
/// Sinks: <c>new Regex(…)</c>, the static <c>Regex.IsMatch/Match/Matches/Replace/Split/Count/EnumerateMatches</c> and
/// <c>[GeneratedRegex]</c>. A match timeout or <c>RegexOptions.NonBacktracking</c> makes any of them safe.
/// </summary>
[LydiusRule(
    "csharp/regex-dos",
    FindingKind.Sast,
    "Regular expression denial of service",
    Severity.Medium,
    "Regexes without a match timeout whose pattern is built from runtime values (not escaped) or nests quantifiers, such as (a+)+.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1333.html")]
public sealed class RegexDosRule : ICSharpRule
{
    private const string Regex = "System.Text.RegularExpressions.Regex";

    private static readonly HashSet<string> StaticMethods = new(StringComparer.Ordinal)
    {
        "IsMatch", "Match", "Matches", "Replace", "Split", "Count", "EnumerateMatches", "EnumerateSplits",
    };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            var sink = node switch
            {
                BaseObjectCreationExpressionSyntax creation => Constructor(creation, model, ct),
                InvocationExpressionSyntax invocation => StaticCall(invocation, model, ct),
                AttributeSyntax attribute => GeneratedRegex(attribute, model, ct),
                _ => null,
            };

            if (sink is not { } s || s.Arguments.Any(a => IsTimeoutOrNonBacktracking(a, model, ct)))
            {
                continue;
            }

            if (model.GetConstantValue(s.Pattern, ct) is { HasValue: true, Value: string pattern })
            {
                if (RegexPattern.NestedQuantifier(pattern) is { } part)
                {
                    yield return new RuleMatch(
                        node,
                        $"The pattern repeats '{part}', which itself repeats: some inputs make the regex engine backtrack for minutes (ReDoS, CWE-1333). Rewrite it without nested quantifiers, or pass a match timeout or RegexOptions.NonBacktracking.");
                }
            }
            else if (!CallsEscape(s.Pattern, model, ct) && StringFlow.HowBuilt(s.Pattern, model, ct) is { } how)
            {
                yield return new RuleMatch(
                    node,
                    $"The regex pattern passed to {s.Name} is built with {how} and runs without a timeout: whoever controls the value can write a pattern that backtracks for minutes (ReDoS, CWE-1333). Escape the value with Regex.Escape, or pass a match timeout or RegexOptions.NonBacktracking.");
            }
        }
    }

    private sealed record Sink(string Name, ExpressionSyntax Pattern, IEnumerable<ExpressionSyntax> Arguments);

    private static Sink? Constructor(BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct)
    {
        if (TypeRef.From(model.GetTypeInfo(creation, ct).Type) is not { } type || !type.Is(Regex) || creation.ArgumentList is not { } list)
        {
            return null;
        }

        var constructor = model.GetSymbolInfo(creation, ct).Symbol as IMethodSymbol;
        return CallTarget.FindArgument(list, constructor, "pattern", 0) is { } pattern
            && model.GetTypeInfo(pattern.Expression, ct).ConvertedType?.SpecialType == SpecialType.System_String
            ? new Sink("new Regex", pattern.Expression, list.Arguments.Select(a => a.Expression))
            : null;
    }

    /// <summary>Regex.IsMatch(input, pattern, …): the pattern is the second argument.</summary>
    private static Sink? StaticCall(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (CallTarget.Of(invocation, model, ct) is not { } call || !StaticMethods.Contains(call.Name)
            || call.ContainingType is not { } type || !type.Is(Regex) || call.Symbol is { IsStatic: false }
            || invocation.Expression is not MemberAccessExpressionSyntax { Expression: var target } || TypeRef.FromSyntax(target) is not { Name: "Regex" })
        {
            return null;
        }

        return call.Argument(invocation.ArgumentList, "pattern", 1) is { } pattern
            ? new Sink($"Regex.{call.Name}", pattern.Expression, invocation.ArgumentList.Arguments.Select(a => a.Expression))
            : null;
    }

    /// <summary>[GeneratedRegex("…", options, matchTimeoutMilliseconds)].</summary>
    private static Sink? GeneratedRegex(AttributeSyntax attribute, SemanticModel model, CancellationToken ct)
    {
        var name = TypeRef.FromSyntax(attribute.Name)?.Name;
        if (name is not ("GeneratedRegex" or "GeneratedRegexAttribute") || attribute.ArgumentList?.Arguments is not [var first, ..] arguments)
        {
            return null;
        }

        // A third argument (or a named matchTimeoutMilliseconds) is a timeout.
        var hasTimeout = arguments.Count >= 3 && arguments[2].NameEquals is null
            || arguments.Any(a => a.NameColon?.Name.Identifier.ValueText == "matchTimeoutMilliseconds");
        return hasTimeout ? null : new Sink("[GeneratedRegex]", first.Expression, arguments.Select(a => a.Expression));
    }

    private static bool IsTimeoutOrNonBacktracking(ExpressionSyntax argument, SemanticModel model, CancellationToken ct)
    {
        if (TypeRef.From(model.GetTypeInfo(argument, ct).Type) is { } type && type.Is("System.TimeSpan"))
        {
            return !IsInfinite(argument);
        }

        // RegexOptions.NonBacktracking, alone or combined with |.
        return argument.DescendantNodesAndSelf().OfType<MemberAccessExpressionSyntax>()
            .Any(m => MemberAssignment.IsEnumMember(m, "System.Text.RegularExpressions.RegexOptions", "NonBacktracking", model, ct));
    }

    /// <summary><c>Regex.InfiniteMatchTimeout</c> and <c>Timeout.InfiniteTimeSpan</c> are no timeout at all.</summary>
    private static bool IsInfinite(ExpressionSyntax argument) =>
        argument is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "InfiniteMatchTimeout" or "InfiniteTimeSpan" or "MaxValue" };

    private static bool CallsEscape(ExpressionSyntax pattern, SemanticModel model, CancellationToken ct)
    {
        var values = new List<ExpressionSyntax> { pattern };
        if (pattern is IdentifierNameSyntax id && model.GetSymbolInfo(id, ct).Symbol is ILocalSymbol local)
        {
            values.AddRange(StringFlow.Assignments(local, id, model, ct));
        }

        return values.SelectMany(v => v.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
            .Any(i => CallTarget.Of(i, model, ct) is { Name: "Escape", ContainingType: { } t } && t.Is(Regex));
    }
}

/// <summary>
/// A small reading of .NET regex syntax, enough to find nested quantifiers: a group repeated without bound
/// (<c>*</c>, <c>+</c>, <c>{n,}</c>) whose body also repeats without bound and has no required plain atom to
/// separate the repetitions. <c>(\w+\s?)*</c> and <c>(a+)+</c> are reported; <c>([a-z]+\.)+</c> is not, since
/// the required dot splits the input in one way only. Overlapping alternations such as <c>(a|aa)+</c> are not detected.
/// </summary>
internal static class RegexPattern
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
        string? found = null;

        while (i < p.Length && p[i] != ')')
        {
            if (p[i] == '|')
            {
                separated &= alternativeSeparated;
                alternativeSeparated = false;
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
                continue;
            }

            unbounded |= max is null || atom.InnerUnbounded;
            alternativeSeparated |= IsRequired(atom, min, max);
        }

        separated &= alternativeSeparated;
        return found;
    }

    /// <summary>An atom of a pattern: a group (with what its body says), a class, an escape, an anchor or a character.</summary>
    private readonly record struct Atom(bool IsGroup = false, bool ZeroWidth = false, bool InnerUnbounded = false, bool InnerSeparated = false);

    /// <summary>A group repeated without bound around a body that repeats without bound and is not separated: <c>(a+)+</c>.</summary>
    private static string? NestedQuantifier(Atom atom, int? max, string group) =>
        atom.IsGroup && !atom.ZeroWidth && max is null && atom.InnerUnbounded && !atom.InnerSeparated ? group : null;

    /// <summary>A plain atom that must appear a fixed number of times, or a required group that is itself separated.</summary>
    private static bool IsRequired(Atom atom, int min, int? max) =>
        min >= 1 && (atom.IsGroup ? atom.InnerSeparated : max == min && max >= 1);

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
                return new Atom(ZeroWidth: ReadEscape(p, ref i));
            case '^' or '$':
                i++;
                return new Atom(ZeroWidth: true);
            default:
                i++;
                return new Atom();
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
