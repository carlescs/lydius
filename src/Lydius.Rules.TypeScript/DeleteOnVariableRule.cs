using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>delete name;</c>: only properties can be deleted. Strict mode rejects it.
/// </summary>
[LydiusRule(
    "typescript/delete-on-variable",
    FindingKind.Sast,
    "delete on a variable",
    Severity.Medium,
    "delete name;: only properties can be deleted. Strict mode rejects it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3001",
    Group = "Reliability")]
public sealed class DeleteOnVariableRule() : TypeScriptNodeRule("unary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) == "delete" && node.Field("argument") is { } value && Ts.Inner(value) is { Kind: "identifier" } ? At(node, "delete removes properties, not variables. Set it to undefined, or let it go out of scope.") : null;
}
