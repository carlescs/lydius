using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Variables declared in one statement and returned or thrown in the next.
/// </summary>
[LydiusRule(
    "typescript/variable-returned-at-once",
    FindingKind.Sast,
    "Variable only returned",
    Severity.Info,
    "Variables declared in one statement and returned or thrown in the next.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1488",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class VariableReturnedAtOnceRule() : TypeScriptNodeRule("return_statement", "throw_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault() is { Kind: "identifier" } value && Ts.Sibling(node, -1) is { Kind: "lexical_declaration" or "variable_declaration" } before && before.NamedChildren.Where(c => c.Kind == "variable_declarator").ToList() is [var declarator]
            && declarator.Field("name")?.Text == value.Text && declarator.Field("type") is null && declarator.Field("value") is not null
            ? At(before, $"Return the value itself, without {value.Text}.")
            : null;
}
