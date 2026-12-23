using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>i = i++</c>, and <c>return i++</c> of a local variable: the new value is thrown away.
/// </summary>
[LydiusRule(
    "typescript/useless-increment",
    FindingKind.Sast,
    "Increment that is lost",
    Severity.Medium,
    "i = i++, and return i++ of a local variable: the new value is thrown away.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2123",
    Group = "Reliability")]
public sealed class UselessIncrementRule() : TypeScriptNodeRule("update_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Children.LastOrDefault() is { Kind: "++" or "--" } && node.Field("argument") is { Kind: "identifier" } name
            && (node.Parent is { Kind: "assignment_expression" } assignment && Ts.Same(assignment.Field("left"), name)
                || node.Parent is { Kind: "return_statement" } && Calls.EnclosingFunction(node) is { } function && (Ts.Own(function).Any(d => d.Kind == "variable_declarator" && d.Field("name")?.Text == name.Text) || Ts.Parameters(function).Exists(p => Ts.ParameterName(p) == name.Text)))
            ? At(node, $"The new value of {name.Text} is lost. Write it before, or leave the operator out.")
            : null;
}
