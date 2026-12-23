using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>arguments.callee</c> and <c>arguments.caller</c>, which strict mode rejects.
/// </summary>
[LydiusRule(
    "typescript/arguments-callee",
    FindingKind.Sast,
    "arguments.callee or caller",
    Severity.Medium,
    "arguments.callee and arguments.caller, which strict mode rejects.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2685",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ArgumentsCalleeRule() : TypeScriptNodeRule("member_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("object")?.Text == "arguments" && node.Field("property")?.Text is "callee" or "caller" ? At(node, "Strict mode and modules reject this. Give the function a name.") : null;
}
