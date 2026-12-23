using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Objects, classes and exports with a member called <c>then</c>: <c>await</c> takes them for promises and calls it.
/// </summary>
[LydiusRule(
    "typescript/then-property",
    FindingKind.Sast,
    "Object with a then method",
    Severity.Medium,
    "Objects, classes and exports with a member called then: await takes them for promises and calls it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7739",
    Group = "Reliability")]
public sealed class ThenPropertyRule() : TypeScriptNodeRule("pair", "method_definition", "function_declaration")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (node.Field("key") ?? node.Field("name")) is { } name && Calls.Name(name) == "then" && (node.Kind != "function_declaration" || node.Parent?.Kind == "export_statement") && (node.Kind != "pair" || Calls.IsFunction(node.Field("value")!)) && node.Parent?.Kind != "class_body"
            ? At(name, "await takes anything with a then for a promise and calls it. Use another name.")
            : null;
}
