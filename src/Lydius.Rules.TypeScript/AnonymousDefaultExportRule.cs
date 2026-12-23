using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>export default function () {}</c> and <c>export default () =&gt; {}</c>: stack traces and searches show no
/// name.
/// </summary>
[LydiusRule(
    "typescript/anonymous-default-export",
    FindingKind.Sast,
    "Default export without a name",
    Severity.Info,
    "export default function () {} and export default () => {}: stack traces and searches show no name.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7726",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class AnonymousDefaultExportRule() : TypeScriptNodeRule("export_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Children.Any(c => c.Kind == "default") && (node.Field("value") ?? node.Field("declaration")) is { } value && Ts.Inner(value) is { Kind: "arrow_function" or "function_expression" or "class" } function && function.Field("name") is null ? At(node, "Stack traces show no name. Give it one.") : null;
}
