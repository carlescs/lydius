using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>import * as name</c> and <c>export * from</c>.
/// </summary>
[LydiusRule(
    "typescript/wildcard-import",
    FindingKind.Sast,
    "Wildcard import",
    Severity.Info,
    "import * as name and export * from.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2208",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class WildcardImportRule() : TypeScriptNodeRule("namespace_import", "export_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Kind == "namespace_import" || node.Children.Any(c => c.Kind == "*") ? At(node, "Name what you need, so readers see where it comes from.") : null;
}
