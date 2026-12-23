using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Elements returned by <c>map</c> without a <c>key</c>: React cannot tell which one changed.
/// </summary>
[LydiusRule(
    "typescript/missing-key",
    FindingKind.Sast,
    "List element without a key",
    Severity.Medium,
    "Elements returned by map without a key: React cannot tell which one changed.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6477",
    Group = "React",
    IsCodeSmell = true)]
public sealed class MissingKeyRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Returned(node) is { Parent: { Kind: "arguments", Parent: { } call } } && Calls.CalleeName(call) is "map" or "flatMap" && Ts.Args(call)[0].EndIndex >= node.EndIndex && !Jsx.Has(node, "key") && !Ts.Callee(call).StartsWith("React.Children", StringComparison.Ordinal) && !Ts.Callee(call).StartsWith("Children", StringComparison.Ordinal) ? At(node, "React cannot tell which element changed. Add a key that belongs to the item.") : null;

    /// <summary>The function whose result the element is.</summary>
    private static TsNode? Returned(TsNode element)
    {
        var node = element.Kind == "jsx_opening_element" ? element.Parent : element;
        while (node?.Parent is { Kind: "parenthesized_expression" or "ternary_expression" } parent)
        {
            node = parent;
        }

        if (node?.Parent is { Kind: "arrow_function" } arrow)
        {
            return arrow;
        }

        return node?.Parent is { Kind: "return_statement" } statement ? Calls.EnclosingFunction(statement) : null;
    }
}
