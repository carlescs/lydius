using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Variables declared with <c>var</c>, which are visible in the whole function and may be declared twice
/// (typescript/prefer-const reports the ones that never change).
/// </summary>
[LydiusRule(
    "typescript/no-var",
    FindingKind.Sast,
    "var",
    Severity.Low,
    "Variables declared with var, which are visible in the whole function and may be declared twice (typescript/prefer-const reports the ones that never change).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3504",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NoVarRule() : TypeScriptNodeRule("variable_declaration")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Ancestors().Any(a => a.Kind == "ambient_declaration") || node.Children.Any(c => c.Kind == "declare") ? null : At(node, "Use const, or let when it changes.");
}
