using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>const b = a.sort()</c> and <c>reverse()</c>: <c>a</c> changes as well.
/// </summary>
[LydiusRule(
    "typescript/misleading-mutation",
    FindingKind.Sast,
    "Array changed in place where a copy seems meant",
    Severity.Medium,
    "const b = a.sort() and reverse(): a changes as well.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4043",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class MisleadingMutationRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Calls.CalleeName(node) is ("reverse" or "sort") and var name && Ts.Args(node).Count <= (name == "sort" ? 1 : 0) && Calls.Receiver(node) is { Kind: "identifier" or "member_expression" } list && node.Parent is { Kind: "variable_declarator" or "assignment_expression" } user
            && !(user.Field("left") is { } left && Ts.Same(left, list)) && !(user.Field("name") is { } target && target.Text == list.Text) && !(list.Kind == "member_expression" && list.Text.Contains("()", StringComparison.Ordinal)))
        {
            return At(node, $"This also changes {list.Text}. Use {(name == "sort" ? "toSorted" : "toReversed")}(), or copy it first.");
        }

        return null;
    }
}
