using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Statements after <c>return</c>, <c>throw</c>, <c>break</c> or <c>continue</c>.
/// </summary>
[LydiusRule(
    "typescript/unreachable-code",
    FindingKind.Sast,
    "Code that never runs",
    Severity.Medium,
    "Statements after return, throw, break or continue.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1763",
    Group = "Reliability")]
public sealed class UnreachableCodeRule() : TypeScriptNodeRule("return_statement", "throw_statement", "break_statement", "continue_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Sibling(node, 1) is { Kind: not ("function_declaration" or "generator_function_declaration" or "empty_statement" or "type_alias_declaration" or "interface_declaration") } next && !(next.Kind == "break_statement" && next.Parent?.Kind is "switch_case" or "switch_default")
            && !(next.Kind == "variable_declaration" && next.NamedChildren.All(d => d.Field("value") is null))
            ? At(next, "The statement before this always leaves, so this never runs. Remove it, or fix the order.")
            : null;
}
