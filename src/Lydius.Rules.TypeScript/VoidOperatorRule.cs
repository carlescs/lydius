using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>void expression</c>, other than for promises left alone on purpose (<c>void f();</c> as a statement).
/// </summary>
[LydiusRule(
    "typescript/void-operator",
    FindingKind.Sast,
    "void operator",
    Severity.Info,
    "void expression, other than for promises left alone on purpose (void f(); as a statement).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3735",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class VoidOperatorRule() : TypeScriptNodeRule("unary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) == "void" && node.Parent?.Kind is not ("expression_statement" or "arrow_function") && node.Field("argument")?.Text != "0" ? At(node, "Write undefined.") : null;
}
