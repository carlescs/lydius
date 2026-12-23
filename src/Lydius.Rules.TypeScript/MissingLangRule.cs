using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>&lt;html&gt;</c> without <c>lang</c>.
/// </summary>
[LydiusRule(
    "typescript/missing-lang",
    FindingKind.Sast,
    "html element without a language",
    Severity.Low,
    "JSX <html> without lang.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5254",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class MissingLangRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) == "html" && (!Jsx.Has(node, "lang") || Jsx.Value(node, "lang") is { } lang && string.IsNullOrWhiteSpace(lang)) ? At(node, "Screen readers do not know how to pronounce the page. Add lang.") : null;
}
