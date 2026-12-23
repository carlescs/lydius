using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Interfaces without members that extend at most one other: they are the same type as <c>{}</c> or the one they
/// extend.
/// </summary>
[LydiusRule(
    "typescript/empty-interface",
    FindingKind.Sast,
    "Empty interface",
    Severity.Low,
    "Interfaces without members that extend at most one other: they are the same type as {} or the one they extend.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4023",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EmptyInterfaceRule() : TypeScriptNodeRule("interface_declaration")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("body") is { } body && !body.NamedChildren.Any() && (node.NamedChildren.FirstOrDefault(c => c.Kind is "extends_type_clause" or "extends_clause")?.NamedChildren.Count() ?? 0) < 2 && !node.Ancestors().Any(a => a.Kind is "ambient_declaration" or "module") ? At(node, "This takes any value. Add members, or use the type it extends.") : null;
}
