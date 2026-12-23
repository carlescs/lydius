using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Unions and intersections with the same type twice, or with <c>any</c>, <c>unknown</c> or <c>never</c>, which
/// swallow the others or add nothing.
/// </summary>
[LydiusRule(
    "typescript/duplicate-type-constituent",
    FindingKind.Sast,
    "Type repeated in a union",
    Severity.Low,
    "Unions and intersections with the same type twice, or with any, unknown or never, which swallow the others or add nothing.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4621",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DuplicateTypeConstituentRule() : TypeScriptNodeRule("union_type", "intersection_type")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Parent?.Kind == node.Kind)
        {
            return null;
        }

        var types = Flatten(node, node.Kind).ToList();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (types.FirstOrDefault(t => !seen.Add(t.Text)) is { } repeated)
        {
            return At(repeated, $"{repeated.Text} is already there. Remove it.");
        }

        if (node.Kind == "union_type" && types.FirstOrDefault(t => t.Text is "any" or "unknown" or "never") is { } swallowing)
        {
            return At(swallowing, swallowing.Text == "never" ? "never adds nothing here. Remove it." : $"With {swallowing.Text}, the other types say nothing. Remove them, or {swallowing.Text}.");
        }

        return null;
    }

    private static IEnumerable<TsNode> Flatten(TsNode node, string kind) => node.Kind == kind ? node.NamedChildren.Where(c => c.Kind != "comment").SelectMany(c => Flatten(c, kind)) : [node];
}
