using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Two links of a file with the same text and different targets (WCAG 2.4.4).
/// </summary>
[LydiusRule(
    "typescript/ambiguous-link",
    FindingKind.Sast,
    "Same link text for different pages",
    Severity.Info,
    "Two links of a file with the same text and different targets (WCAG 2.4.4).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1101",
    Group = "Accessibility",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class AmbiguousLinkRule : ITypeScriptRule
{
    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return tree.Nodes("jsx_opening_element")
            .Where(e => Jsx.Tag(e) == "a" && Jsx.Value(e, "href") is { Length: > 0 } && Jsx.Attribute(e, "aria-label") is null && Jsx.Children(e) is [{ Kind: "jsx_text" }])
            .GroupBy(e => Jsx.Children(e)[0].Text.Trim(), StringComparer.OrdinalIgnoreCase)
            .SelectMany(g => g.Where(e => Jsx.Value(e, "href") != Jsx.Value(g.First(), "href")))
            .Select(e => new TsRuleMatch(e, "Another link with this text goes elsewhere. Say in the text, or in aria-label, where this goes."));
    }
}
