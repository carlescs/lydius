using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>shouldComponentUpdate</c> in classes that extend <c>PureComponent</c>, which already has one.
/// </summary>
[LydiusRule(
    "typescript/should-update-in-pure-component",
    FindingKind.Sast,
    "shouldComponentUpdate in a PureComponent",
    Severity.Low,
    "shouldComponentUpdate in classes that extend PureComponent, which already has one.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6763",
    Group = "React",
    IsCodeSmell = true)]
public sealed class ShouldUpdateInPureComponentRule() : TypeScriptNodeRule("method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("name")?.Text == "shouldComponentUpdate" && node.Parent?.Parent?.NamedChildren.FirstOrDefault(c => c.Kind == "class_heritage")?.Text.Contains("PureComponent", StringComparison.Ordinal) == true ? At(node.Field("name")!, "PureComponent compares props and state itself. Extend Component, or remove this.") : null;
}
