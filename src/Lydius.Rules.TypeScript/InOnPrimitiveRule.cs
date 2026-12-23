using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>'a' in 'text'</c> throws a TypeError.
/// </summary>
[LydiusRule(
    "typescript/in-on-primitive",
    FindingKind.Sast,
    "in on a string or number",
    Severity.High,
    "'a' in 'text' throws a TypeError.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3785",
    Group = "Reliability")]
public sealed class InOnPrimitiveRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) == "in" && node.Field("right") is { Kind: "string" or "number" or "template_string" or "true" or "false" } ? At(node, "in only works on objects, so this throws. Use includes().") : null;
}
