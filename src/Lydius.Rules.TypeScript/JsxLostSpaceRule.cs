using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Text on one line and an inline element on the next: JSX drops the line break, so the words stick together.
/// </summary>
[LydiusRule(
    "typescript/jsx-lost-space",
    FindingKind.Sast,
    "Space that JSX removes",
    Severity.Info,
    "Text on one line and an inline element on the next: JSX drops the line break, so the words stick together.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6772",
    Group = "React",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class JsxLostSpaceRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        var element = node.Kind == "jsx_opening_element" ? node.Parent : node;
        return element is not null && Jsx.Tag(node) is "a" or "b" or "i" or "em" or "strong" or "code" or "span" or "kbd" or "abbr" && element!.Parent is { Kind: "jsx_element" } parent
            && parent.NamedChildren.LastOrDefault(c => c.EndIndex <= element.StartIndex) is { Kind: "jsx_text" } text && text.Text.TrimEnd() is [.., var last] trimmed && char.IsLetterOrDigit(last) && text.Text[trimmed.Length..].Contains('\n', StringComparison.Ordinal)
            ? At(node, "JSX drops the line break before this, so the words stick together. Add {' '}.") : null;
    }
}
