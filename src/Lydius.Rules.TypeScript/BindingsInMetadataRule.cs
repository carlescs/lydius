using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>inputs: […]</c> and <c>outputs: […]</c> in <c>@Component</c> and <c>@Directive</c>.
/// </summary>
[LydiusRule(
    "typescript/bindings-in-metadata",
    FindingKind.Sast,
    "Inputs or outputs listed in the decorator",
    Severity.Info,
    "inputs: […] and outputs: […] in @Component and @Directive.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7650",
    Group = "Angular",
    IsCodeSmell = true)]
public sealed class BindingsInMetadataRule() : TypeScriptNodeRule("pair")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("key")?.Text is "inputs" or "outputs" && node.Field("value")?.Kind == "array" && node.Parent?.Parent?.Parent is { Kind: "call_expression", Parent.Kind: "decorator" } call && Ts.Callee(call) is "Component" or "Directive" ? At(node, "Declare them on the fields, with input() and output(), where readers look.") : null;
}
