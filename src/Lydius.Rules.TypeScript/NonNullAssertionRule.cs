using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>value!</c> tells the compiler to stop checking.
/// </summary>
[LydiusRule(
    "typescript/non-null-assertion",
    FindingKind.Sast,
    "Non-null assertion",
    Severity.Info,
    "value! tells the compiler to stop checking.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2966",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NonNullAssertionRule() : TypeScriptNodeRule("non_null_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        At(node, "The compiler trusts this, and nothing checks it. Test the value, or use ?. or ??.");
}
