using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Overload signatures with other members between them.
/// </summary>
[LydiusRule(
    "typescript/overloads-apart",
    FindingKind.Sast,
    "Overloads declared apart",
    Severity.Info,
    "Overload signatures with other members between them.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4136",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class OverloadsApartRule() : TypeScriptNodeRule("method_signature", "function_signature")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("name")?.Text is { } name && node.Parent is { } body && body.NamedChildren.Where(c => c.Kind != "comment").ToList() is { } members && members.FindIndex(m => m.Equals(node)) is > 1 and var index && members[index - 1].Field("name")?.Text != name && members.Take(index - 1).Any(m => m.Kind == node.Kind && m.Field("name")?.Text == name)
            ? At(node, $"Put the overloads of {name} next to each other.")
            : null;
}
