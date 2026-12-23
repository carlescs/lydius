using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>this.count = 0</c> in a constructor, where the field itself can say <c>count = 0</c>.
/// </summary>
[LydiusRule(
    "typescript/constant-set-in-constructor",
    FindingKind.Sast,
    "Constant field set in the constructor",
    Severity.Info,
    "this.count = 0 in a constructor, where the field itself can say count = 0.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7757",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ConstantSetInConstructorRule() : TypeScriptNodeRule("assignment_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("left") is { Kind: "member_expression" } left && left.Field("object")?.Kind == "this" && node.Field("right") is { } value && Ts.IsLiteral(value) && node.Parent is { Kind: "expression_statement", Parent: { Kind: "statement_block", Parent: { Kind: "method_definition" } method } } && method.Field("name")?.Text == "constructor" ? At(node, $"Write {left.Field("property")?.Text} = {value.Text} in the class itself.") : null;
}
