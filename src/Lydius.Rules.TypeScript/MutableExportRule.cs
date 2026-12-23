using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>export let</c> and <c>export var</c>: importers see it change under them.
/// </summary>
[LydiusRule(
    "typescript/mutable-export",
    FindingKind.Sast,
    "Variable exported with let",
    Severity.Low,
    "export let and export var: importers see it change under them.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6861",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class MutableExportRule() : TypeScriptNodeRule("export_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("declaration") is { } declaration && declaration.Children.FirstOrDefault()?.Kind is "let" or "var" && !node.Ancestors().Any(a => a.Kind == "ambient_declaration") ? At(node, "Importers see this change under them. Export a const, or a function that gives the value.") : null;
}
