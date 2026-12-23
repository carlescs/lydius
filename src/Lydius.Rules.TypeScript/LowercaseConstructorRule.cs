using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>new name()</c>: names of constructors start with a capital letter.
/// </summary>
[LydiusRule(
    "typescript/lowercase-constructor",
    FindingKind.Sast,
    "Constructor with a small first letter",
    Severity.Low,
    "new name(): names of constructors start with a capital letter.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2430",
    Group = "Naming",
    IsCodeSmell = true)]
public sealed class LowercaseConstructorRule() : TypeScriptNodeRule("new_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("constructor") is { Kind: "identifier" } name && char.IsAsciiLetterLower(name.Text[0]) && node.Tree.Nodes("function_declaration", "class_declaration").Any(d => d.Field("name")?.Text == name.Text) ? At(name, $"Readers take {name.Text} for an ordinary function. Start it with a capital letter.") : null;
}
