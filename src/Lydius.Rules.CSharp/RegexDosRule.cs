using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Analysis;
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
    HelpUri = "https://cwe.mitre.org/data/definitions/1333.html",
    Group = "Denial of service",
    IsSecurityHotspot = true)]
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
