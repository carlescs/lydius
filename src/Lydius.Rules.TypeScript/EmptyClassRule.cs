using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Classes without members, base class or decorator.
/// </summary>
[LydiusRule(
    "typescript/empty-class",
    FindingKind.Sast,
    "Empty class",
    Severity.Low,
    "Classes without members, base class or decorator.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2094",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EmptyClassRule() : TypeScriptNodeRule("class_declaration")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("body") is { } body && !body.NamedChildren.Any() && !node.NamedChildren.Any(c => c.Kind is "class_heritage" or "decorator") && node.Parent?.NamedChildren.Any(c => c.Kind == "decorator") != true ? At(node, "This holds nothing. Remove it, or use an interface.") : null;
}
