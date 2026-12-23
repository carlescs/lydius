using System.Globalization;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>this.timeout(0)</c> in Mocha, and numbers too large for a timer, which turn the limit off too.
/// </summary>
[LydiusRule(
    "typescript/test-timeout-disabled",
    FindingKind.Sast,
    "Test without a time limit",
    Severity.Low,
    "this.timeout(0) in Mocha, and numbers too large for a timer, which turn the limit off too.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6080",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class TestTimeoutDisabledRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) == "this.timeout" && Ts.Args(node) is [{ Kind: "number" } limit] && double.TryParse(limit.Text.Replace("_", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture, out var value) && value is 0 or > 2147483647 ? At(node, "A test that hangs now hangs the whole run. Give it a limit.") : null;
}
