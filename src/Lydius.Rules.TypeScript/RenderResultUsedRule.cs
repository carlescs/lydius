using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>const app = ReactDOM.render(…)</c>: newer versions return nothing.
/// </summary>
[LydiusRule(
    "typescript/render-result-used",
    FindingKind.Sast,
    "Result of ReactDOM.render used",
    Severity.Low,
    "const app = ReactDOM.render(…): newer versions return nothing.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6750",
    Group = "React",
    IsCodeSmell = true)]
public sealed class RenderResultUsedRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) is "ReactDOM.render" && node.Parent?.Kind is "variable_declarator" or "assignment_expression" or "return_statement" ? At(node, "Newer versions return nothing. Use a ref.") : null;
}
