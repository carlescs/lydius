using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>&lt;&gt;&lt;A /&gt;&lt;/&gt;</c>: the fragment adds nothing.
/// </summary>
[LydiusRule(
    "typescript/useless-fragment",
    FindingKind.Sast,
    "Fragment around one element",
    Severity.Info,
    "<><A /></>: the fragment adds nothing.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6749",
    Group = "React",
    IsCodeSmell = true)]
public sealed class UselessFragmentRule() : TypeScriptNodeRule("jsx_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("open_tag") is { } open && Jsx.Tag(open) is "" or "Fragment" or "React.Fragment" && !open.NamedChildren.Any(c => c.Kind == "jsx_attribute") && Jsx.Children(open) is [{ Kind: "jsx_element" or "jsx_self_closing_element" }] ? At(node, "Return the element itself.") : null;
}
