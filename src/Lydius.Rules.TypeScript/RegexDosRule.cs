using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Regular expressions that can backtrack for a very long time (JavaScript's engine has no match timeout):
/// <list type="bullet">
/// <item><c>new RegExp(…)</c> with a pattern built (see <see cref="StringFlow"/>) from a parameter or request data
/// and not escaped (no call named like <c>escape</c>, nor <c>replace(…, '\\$&amp;')</c>): whoever controls the value
/// writes the pattern. Counts in braces (<c>{1,${width}}</c>) are not reported;</item>
/// <item>regex literals and constant patterns with a nested quantifier, such as <c>(a+)+</c> or <c>^(\w+\s?)*$</c>
/// (see <see cref="RegexPattern"/>).</item>
/// </list>
/// </summary>
[LydiusRule(
    "typescript/regex-dos",
    FindingKind.Sast,
    "Regular expression denial of service",
    Severity.Medium,
    "Regexes whose pattern is built from parameters or request data (not escaped) or nests quantifiers, such as (a+)+.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1333.html",
    Group = "Denial of service",
    IsSecurityHotspot = true)]
public sealed class RegexDosRule : ITypeScriptRule
{
    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Root.Descendants())
        {
            var match = node.Kind switch
            {
                "regex" => Literal(node),
                "new_expression" or "call_expression" when IsRegExp(node) => Constructed(node),
                _ => null,
            };
            if (match is not null)
            {
                yield return match;
            }
        }
    }

    private static TsRuleMatch? Literal(TsNode regex) =>
        regex.Field("pattern")?.Text is { } pattern && RegexPattern.NestedQuantifier(pattern) is { } part ? Nested(regex, part) : null;

    private static TsRuleMatch? Constructed(TsNode creation)
    {
        if (StringFlow.Arguments(creation) is not [var pattern, ..])
        {
            return null;
        }

        if (TsSyntaxTree.StringValue(pattern) is { } constant)
        {
            return RegexPattern.NestedQuantifier(constant) is { } part ? Nested(creation, part) : null;
        }

        return !IsEscaped(pattern, 0) && ReachesInput(pattern, 0) && StringFlow.HowBuilt(pattern) is { } how
            ? new TsRuleMatch(
                creation,
                $"The regex pattern is built with {how}: whoever controls the value can write a pattern that backtracks for minutes (ReDoS, CWE-1333). Escape the value (replace(/[.*+?^${{}}()|[\\]\\\\]/g, '\\\\$&')) before building the pattern.")
            : null;
    }

    /// <summary>
    /// Whether the pattern holds a parameter or request data, other than a count in braces (<c>{1,${n}}</c>). Patterns
    /// built from the function's own values (a list of keywords joined with <c>|</c>) are left out: their author writes them.
    /// </summary>
    private static bool ReachesInput(TsNode expression, int depth)
    {
        expression = TsSyntaxTree.Unwrap(expression);
        if (depth > 4)
        {
            return false;
        }

        return expression.Kind switch
        {
            "identifier" => StringFlow.IsParameter(expression) || StringFlow.Values(expression).Any(v => ReachesInput(v, depth + 1)),
            "member_expression" or "subscript_expression" => RequestData.Contains(expression),
            "template_string" => TemplateReachesInput(expression, depth),
            "binary_expression" => SumReachesInput(expression, depth),
            "ternary_expression" => expression.NamedChildren.Skip(1).Any(b => ReachesInput(b, depth + 1)),
            "augmented_assignment_expression" => expression.Field("right") is { } added && ReachesInput(added, depth + 1),
            "call_expression" when Calls.CalleeName(expression) is "concat" or "join" =>
                StringFlow.Arguments(expression).Append(Calls.Receiver(expression)).OfType<TsNode>().Any(a => ReachesInput(a, depth + 1)),
            "array" => expression.NamedChildren.Any(e => ReachesInput(e, depth + 1)),
            _ => false,
        };
    }

    /// <summary>A substitution that is not a count in braces holds input.</summary>
    private static bool TemplateReachesInput(TsNode template, int depth) => template.NamedChildren
        .Where(c => c.Kind == "template_substitution")
        .Where(s => !AfterBrace(template.Text[..Math.Max(0, template.Text.IndexOf(s.Text, StringComparison.Ordinal))]))
        .SelectMany(s => s.NamedChildren)
        .Any(v => ReachesInput(v, depth + 1));

    /// <summary><c>a + b</c>: either side holds input, unless the right side is a count after <c>'{'</c>.</summary>
    private static bool SumReachesInput(TsNode sum, int depth)
    {
        if (sum.Field("left") is not { } left || sum.Field("right") is not { } right)
        {
            return false;
        }

        var isCount = TsSyntaxTree.StringValue(left) is { } before && AfterBrace(before);
        return ReachesInput(left, depth + 1) || !isCount && ReachesInput(right, depth + 1);
    }

    /// <summary>Text ending inside a quantifier's braces: <c>{</c> or <c>{2,</c>.</summary>
    private static bool AfterBrace(string text) =>
        text.TrimEnd().LastIndexOf('{') is var open and >= 0 && text[(open + 1)..].All(c => char.IsAsciiDigit(c) || c is ',' or ' ');

    private static TsRuleMatch Nested(TsNode node, string part) => new(
        node,
        $"The pattern repeats '{part}', which itself repeats: some inputs make the regex engine backtrack for minutes (ReDoS, CWE-1333). Rewrite it without nested quantifiers.");

    private static bool IsRegExp(TsNode node) => (node.Field("constructor") ?? node.Field("function")) is { } callee
        && TsSyntaxTree.Unwrap(callee).Text is "RegExp" or "globalThis.RegExp" or "window.RegExp";

    /// <summary>A call named like <c>escapeRegExp</c>, <c>quote</c>, or <c>replace(…, '\\$&amp;')</c>, in the value or a variable it reads.</summary>
    private static bool IsEscaped(TsNode expression, int depth) =>
        depth <= 2 && (expression.Kind == "call_expression" ? [expression] : expression.Descendants("call_expression")).Any(IsEscapeCall)
        || depth < 2 && (expression.Kind == "identifier" ? [expression] : expression.Descendants("identifier"))
            .SelectMany(StringFlow.Values).Any(v => IsEscaped(v, depth + 1));

    private static bool IsEscapeCall(TsNode call) => Calls.CalleeName(call) is { } name
        && (name.Contains("escape", StringComparison.OrdinalIgnoreCase) || name.Contains("quote", StringComparison.OrdinalIgnoreCase)
            || name is "replace" or "replaceAll" && StringFlow.Arguments(call) is [_, var replacement, ..] && TsSyntaxTree.StringValue(replacement)?.Contains("$&", StringComparison.Ordinal) == true);
}
