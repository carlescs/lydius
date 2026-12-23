using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Express's <c>errorhandler()</c> used without a check of the environment: it shows stack traces to visitors.
/// </summary>
[LydiusRule(
    "typescript/debug-in-production",
    FindingKind.Sast,
    "Error details shown to everyone",
    Severity.Low,
    "Express's errorhandler() used without a check of the environment: it shows stack traces to visitors.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4507",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class DebugInProductionRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("function") is { Kind: "identifier" } callee && node.Tree.Resolve(callee) is { Module: "errorhandler" } && !node.Ancestors().Any(a => a.Kind is "if_statement" or "ternary_expression" || a.Kind == "binary_expression")
            ? At(node, "This shows stack traces to whoever causes an error. Use it in development only.")
            : null;
}
