using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Strings with two or more <c>\\</c>, where <c>String.raw</c> writes them once.
/// </summary>
[LydiusRule(
    "typescript/escaped-backslashes",
    FindingKind.Sast,
    "Text full of escaped backslashes",
    Severity.Info,
    "Strings with two or more \\\\, where String.raw writes them once.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7780",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EscapedBackslashesRule() : TypeScriptNodeRule("string")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Text.Split(@"\\").Length > 2 && node.Parent?.Kind is not ("import_statement" or "export_statement" or "jsx_attribute" or "literal_type" or "pair") && !node.Text.Contains('`', StringComparison.Ordinal) ? At(node, "Write String.raw`…` with single backslashes.") : null;
}
