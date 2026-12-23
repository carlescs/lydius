using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>set</c> accessors without a <c>get</c> of the same name in the class or object.
/// </summary>
[LydiusRule(
    "typescript/setter-without-getter",
    FindingKind.Sast,
    "Property that can only be written",
    Severity.Low,
    "set accessors without a get of the same name in the class or object.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2376",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class SetterWithoutGetterRule() : TypeScriptNodeRule("method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Children.Any(c => c.Kind == "set") && node.Field("name") is { } name && node.Parent is { } body && !body.NamedChildren.Any(m => m.Kind == "method_definition" && m.Children.Any(c => c.Kind == "get") && m.Field("name")?.Text == name.Text) && !node.NamedChildren.Any(c => c.Kind == "decorator") && !(Ts.IsDecorated(node))
            && !(body.Parent?.NamedChildren.Any(c => c.Kind == "class_heritage") ?? false)
            ? At(name, $"Reading {name.Text} gives undefined. Add a getter, or make it a method.")
            : null;
}
