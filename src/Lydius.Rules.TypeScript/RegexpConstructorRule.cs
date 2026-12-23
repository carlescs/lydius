using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>new RegExp('…')</c> with constant text: a literal needs no double backslashes and is checked when the file
/// loads.
/// </summary>
[LydiusRule(
    "typescript/regexp-constructor",
    FindingKind.Sast,
    "RegExp built from a constant",
    Severity.Info,
    "new RegExp('…') with constant text: a literal needs no double backslashes and is checked when the file loads.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6325",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RegexpConstructorRule() : TypeScriptNodeRule("new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) == "RegExp" && Ts.Args(node) is [{ Kind: "string" } pattern, ..] args && args.TrueForAll(a => a.Kind == "string") && !pattern.Text.Contains('/', StringComparison.Ordinal) && pattern.Text.Length > 2 ? At(node, "Write it as /…/.") : null;
}
