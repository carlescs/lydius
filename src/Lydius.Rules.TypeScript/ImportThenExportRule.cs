using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>import { a } from 'b'; export { a };</c>, where <c>export { a } from 'b'</c> says it.
/// </summary>
[LydiusRule(
    "typescript/import-then-export",
    FindingKind.Sast,
    "Import only to export",
    Severity.Info,
    "import { a } from 'b'; export { a };, where export { a } from 'b' says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7763",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class ImportThenExportRule() : TypeScriptNodeRule("export_specifier")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Parent?.Field("source") is null && node.Field("name") is { } name && Ts.Count(node.Tree, name.Text) == 2 && node.Tree.Nodes("import_specifier").Any(s => s.Field("alias") is null && s.Field("name")?.Text == name.Text) ? At(node, $"Write export {{ {name.Text} }} from ….") : null;
}
