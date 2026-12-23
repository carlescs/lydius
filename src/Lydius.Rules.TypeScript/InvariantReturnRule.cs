using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions with several <c>return</c>s of the same literal.
/// </summary>
[LydiusRule(
    "typescript/invariant-return",
    FindingKind.Sast,
    "Function that always returns the same",
    Severity.Medium,
    "Functions with several returns of the same literal.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3516",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class InvariantReturnRule() : TypeScriptNodeRule("function_declaration", "function_expression", "arrow_function", "method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("body") is { Kind: "statement_block" } body && Ts.Own(body).Where(n => n.Kind == "return_statement").ToList() is { Count: > 1 } returns && returns.TrueForAll(r => r.NamedChildren.FirstOrDefault() is { } value && Ts.IsLiteral(value) && !Ts.IsNullish(value) && value.Text == returns[0].NamedChildren.First().Text) && Ts.Statements(body)[^1].Kind == "return_statement"
            && !node.Descendants().Any(d => d.Kind is "yield_expression")
            ? At(node.Field("name") ?? node, "Every way through this returns the same value. Return nothing, or fix one of them.")
            : null;
}
