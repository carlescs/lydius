using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>import { a as a }</c>, <c>export { a as a }</c> and <c>const { a: a } = b</c>.
/// </summary>
[LydiusRule(
    "typescript/useless-rename",
    FindingKind.Sast,
    "Renamed to the same name",
    Severity.Info,
    "import { a as a }, export { a as a } and const { a: a } = b.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6650",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessRenameRule() : TypeScriptNodeRule("import_specifier", "export_specifier", "pair_pattern")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (node.Field("name") ?? node.Field("key"))?.Text is { } from && (node.Field("alias") ?? node.Field("value"))?.Text == from ? At(node, $"Write {from}.") : null;
}
