using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>Name.prototype.method = function …</c> instead of a class.
/// </summary>
[LydiusRule(
    "typescript/prototype-assignment",
    FindingKind.Sast,
    "Method added to a prototype",
    Severity.Info,
    "Name.prototype.method = function … instead of a class.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3525",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class PrototypeAssignmentRule() : TypeScriptNodeRule("assignment_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("left") is { Kind: "member_expression" } left && left.Field("object") is { Kind: "member_expression" } prototype && prototype.Field("property")?.Text == "prototype" && node.Field("right") is { } value && Calls.IsFunction(value) ? At(node, "Declare a class with this method.") : null;
}
