using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>let</c>, <c>const</c>, <c>class</c> and functions directly in a <c>case</c>: every other case sees them, unset.
/// </summary>
[LydiusRule(
    "typescript/declaration-in-case",
    FindingKind.Sast,
    "Variable declared in a case without braces",
    Severity.Low,
    "let, const, class and functions directly in a case: every other case sees them, unset.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6836",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class DeclarationInCaseRule() : TypeScriptNodeRule("lexical_declaration", "class_declaration", "function_declaration")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind is "switch_case" or "switch_default" ? At(node, "The other cases see this too, without a value. Put the case in braces.") : null;
}
