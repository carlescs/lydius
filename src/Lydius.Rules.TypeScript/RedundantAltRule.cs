using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>alt</c> texts with the word image, photo or picture.
/// </summary>
[LydiusRule(
    "typescript/redundant-alt",
    FindingKind.Sast,
    "alt that says it is an image",
    Severity.Info,
    "JSX alt texts with the word image, photo or picture.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6851",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class RedundantAltRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) == "img" && Jsx.Value(node, "alt") is { } alt && alt.Split(' ', ',', '.').Any(w => w.ToLowerInvariant() is "image" or "photo" or "picture") ? At(Jsx.Attribute(node, "alt")!, "Screen readers already say that it is an image. Say what it shows.") : null;
}
