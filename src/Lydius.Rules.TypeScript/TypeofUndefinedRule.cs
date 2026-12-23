using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>typeof a === 'undefined'</c>: <c>a === undefined</c> does the same for declared names.
/// </summary>
[LydiusRule(
    "typescript/typeof-undefined",
    FindingKind.Sast,
    "typeof compared with 'undefined'",
    Severity.Info,
    "typeof a === 'undefined': a === undefined does the same for declared names.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7741",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TypeofUndefinedRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) is "===" or "!==" or "==" or "!=" && node.Field("left") is { Kind: "unary_expression" } left && Ts.Op(left) == "typeof" && node.Field("right")?.Text.Trim('\'', '"', '`') == "undefined" && left.Field("argument") is { } value && (value.Kind == "member_expression" || Ts.Declared(node.Tree, value.Text).Count > 0) ? At(node, $"Write {value.Text} {Ts.Op(node)} undefined.") : null;
}
