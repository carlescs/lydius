using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a = a || 'b'</c> as the first use of a parameter, where <c>function f(a = 'b')</c> says it.
/// </summary>
[LydiusRule(
    "typescript/default-set-in-body",
    FindingKind.Sast,
    "Default given in the body",
    Severity.Info,
    "a = a || 'b' as the first use of a parameter, where function f(a = 'b') says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7760",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class DefaultSetInBodyRule() : TypeScriptNodeRule("assignment_expression", "augmented_assignment_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("left") is { Kind: "identifier" } name && node.Parent is { Kind: "expression_statement", Parent: { Kind: "statement_block", Parent: { } function } body } statement && Calls.IsFunction(function) && Ts.Parameters(function).Find(p => Ts.ParameterName(p) == name.Text) is { } parameter && parameter.Kind is "identifier" or "required_parameter" or "optional_parameter" && parameter.Field("value") is null
            && Default(node, name.Text) is { } value && Ts.IsLiteral(value) && !Ts.Statements(body).TakeWhile(s => !s.Equals(statement)).Any(s => s.Descendants("identifier").Any(i => i.Text == name.Text)) && !parameter.Text.Contains("null", StringComparison.Ordinal))
        {
            return At(node, $"Write {name.Text} = {value.Text} in the parameters.");
        }

        return null;
    }

    /// <summary>The value in <c>a ??= value</c> or <c>a = a ?? value</c>.</summary>
    private static TsNode? Default(TsNode node, string name)
    {
        if (node.Kind == "augmented_assignment_expression")
        {
            return Ts.Op(node) is "??=" ? node.Field("right") : null;
        }

        return node.Field("right") is { Kind: "binary_expression" } choice && Ts.Op(choice) is "??" && choice.Field("left")?.Text == name ? choice.Field("right") : null;
    }
}
