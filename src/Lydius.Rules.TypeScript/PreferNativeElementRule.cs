using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>&lt;div role="button"&gt;</c> in JSX, where <c>&lt;button&gt;</c> does the same and more.
/// </summary>
[LydiusRule(
    "typescript/prefer-native-element",
    FindingKind.Sast,
    "Role that an HTML element has by itself",
    Severity.Info,
    "<div role=\"button\"> in JSX, where <button> does the same and more.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6819",
    Group = "Accessibility",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class PreferNativeElementRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) is "div" or "span" && Jsx.Value(node, "role") is { } role && Aria.NativeElement(role) is { } native ? At(node, $"Use <{native}>, which has this role and its behaviour.") : null;
}
