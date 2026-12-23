using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>class</c>, <c>for</c>, <c>onclick</c>, <c>tabindex</c>… on HTML elements in React files.
/// </summary>
[LydiusRule(
    "typescript/unknown-jsx-attribute",
    FindingKind.Sast,
    "HTML attribute name that React does not know",
    Severity.Low,
    "class, for, onclick, tabindex… on HTML elements in React files.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6747",
    Group = "React",
    IsCodeSmell = true)]
public sealed class UnknownJsxAttributeRule() : TypeScriptNodeRule("jsx_attribute")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { } element && Jsx.IsHtml(element) && node.NamedChildren.FirstOrDefault()?.Text is { } name && Names.GetValueOrDefault(name) is { } right && node.Tree.Imports.Values.Any(i => i.Module == "react") ? At(node, $"React calls this {right}.") : null;

    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["class"] = "className", ["for"] = "htmlFor", ["onclick"] = "onClick", ["onchange"] = "onChange", ["oninput"] = "onInput", ["onsubmit"] = "onSubmit", ["tabindex"] = "tabIndex", ["readonly"] = "readOnly", ["maxlength"] = "maxLength", ["colspan"] = "colSpan", ["rowspan"] = "rowSpan",
        ["autocomplete"] = "autoComplete", ["autofocus"] = "autoFocus", ["crossorigin"] = "crossOrigin", ["srcset"] = "srcSet", ["stroke-width"] = "strokeWidth", ["fill-rule"] = "fillRule", ["clip-path"] = "clipPath", ["stroke-linecap"] = "strokeLinecap", ["stroke-linejoin"] = "strokeLinejoin", ["clip-rule"] = "clipRule", ["contenteditable"] = "contentEditable", ["charset"] = "charSet",
    };
}
