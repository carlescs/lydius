using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>&lt;my_Widget /&gt;</c> and <c>&lt;My_Widget /&gt;</c>: components are written <c>MyWidget</c>.
/// </summary>
[LydiusRule(
    "typescript/component-naming",
    FindingKind.Sast,
    "Component not in PascalCase",
    Severity.Info,
    "<my_Widget /> and <My_Widget />: components are written MyWidget.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6770",
    Group = "React",
    IsCodeSmell = true)]
public sealed class ComponentNamingRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) is [>= 'A' and <= 'Z', ..] tag && tag.Contains('_', StringComparison.Ordinal) && tag.Any(char.IsAsciiLetterLower) ? At(node, $"Write {tag} in PascalCase.") : null;
}
