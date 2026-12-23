using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX fields whose <c>autoComplete</c> is not one that browsers know.
/// </summary>
[LydiusRule(
    "typescript/invalid-autocomplete",
    FindingKind.Sast,
    "Unknown autocomplete value",
    Severity.Low,
    "JSX fields whose autoComplete is not one that browsers know.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6840",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class InvalidAutocompleteRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) is "input" or "select" or "textarea" && Jsx.Value(node, "autoComplete") is { } value && !Aria.IsAutocomplete(value) ? At(Jsx.Attribute(node, "autoComplete")!, $"Browsers do not know \"{value}\", so they fill nothing in.") : null;
}
