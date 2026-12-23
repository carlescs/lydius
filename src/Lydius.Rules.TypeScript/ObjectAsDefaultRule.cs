using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>function f(options = { a: 1, b: 2 })</c>: who passes <c>{ a: 3 }</c> loses <c>b</c>.
/// </summary>
[LydiusRule(
    "typescript/object-as-default",
    FindingKind.Sast,
    "Object with values as a default parameter",
    Severity.Info,
    "function f(options = { a: 1, b: 2 }): who passes { a: 3 } loses b.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7737",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ObjectAsDefaultRule() : TypeScriptNodeRule("required_parameter", "assignment_pattern")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (node.Field("value") ?? node.Field("right")) is { Kind: "object" } value && value.NamedChildren.Any(c => c.Kind != "comment") && (node.Field("pattern") ?? node.Field("left"))?.Kind == "identifier" && (node.Parent?.Kind == "formal_parameters") ? At(value, "Who passes one of them loses the others. Destructure: ({ a = 1, b = 2 } = {}).") : null;
}
