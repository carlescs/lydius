using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>import { default as a }</c> and <c>export { a as default }</c>.
/// </summary>
[LydiusRule(
    "typescript/roundabout-default-import",
    FindingKind.Sast,
    "default imported or exported by name",
    Severity.Info,
    "import { default as a } and export { a as default }.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7734",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class RoundaboutDefaultImportRule() : TypeScriptNodeRule("import_specifier", "export_specifier")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Kind == "import_specifier" && node.Field("name")?.Text == "default" && node.Field("alias") is { } alias)
        {
            return At(node, $"Write import {alias.Text} from ….");
        }

        return node.Kind == "export_specifier" && node.Field("alias")?.Text == "default" && node.Parent?.Parent?.Field("source") is null ? At(node, $"Write export default {node.Field("name")?.Text}.") : null;
    }
}
