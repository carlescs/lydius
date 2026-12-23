using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Branches of an <c>if</c> chain or <c>case</c>s with the same body of two lines or more as the one before.
/// </summary>
[LydiusRule(
    "typescript/duplicate-branch",
    FindingKind.Sast,
    "Two branches that do the same",
    Severity.Low,
    "Branches of an if chain or cases with the same body of two lines or more as the one before.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1871",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DuplicateBranchRule() : TypeScriptNodeRule("if_statement", "switch_case")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Body(node) is { Count: > 0 } body && body[^1].EndLine - body[0].StartLine >= 1 && Before(node) is { } earlier
            && Body(earlier) is { } other && other.Count == body.Count && other.Zip(body).All(p => p.First.Text == p.Second.Text))
        {
            return At(node, "The branch before does the same. Join their conditions, or fix the copy.");
        }

        return null;
    }

    private static List<TsNode>? Body(TsNode node)
    {
        if (node.Kind == "switch_case")
        {
            return Ts.Statements(node);
        }

        return node.Field("consequence") is { } then ? Ts.Statements(then) : null;
    }

    /// <summary>The case, or the if statement, just before this one.</summary>
    private static TsNode? Before(TsNode node)
    {
        if (node.Kind == "switch_case")
        {
            return node.Parent!.NamedChildren.TakeWhile(c => !c.Equals(node)).LastOrDefault(c => c.Kind == "switch_case");
        }

        return node.Parent is { Kind: "else_clause", Parent: { } before } ? before : null;
    }
}
