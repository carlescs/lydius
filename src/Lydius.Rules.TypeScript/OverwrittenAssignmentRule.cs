using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Variables assigned in one statement and again in the next, which does not read them.
/// </summary>
[LydiusRule(
    "typescript/overwritten-assignment",
    FindingKind.Sast,
    "Value overwritten before it is read",
    Severity.Low,
    "Variables assigned in one statement and again in the next, which does not read them.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1854",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class OverwrittenAssignmentRule() : TypeScriptNodeRule("expression_statement")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.NamedChildren.FirstOrDefault() is not { Kind: "assignment_expression" } assignment || assignment.Field("left") is not { Kind: "identifier" } name || Ts.Sibling(node, -1) is not { } before)
        {
            return null;
        }

        var earlier = Value(before, name.Text);
        return earlier is not null && !(before.Kind != "expression_statement" && (Ts.IsLiteral(earlier) || Ts.IsNullish(earlier) || earlier.Kind is "array" or "object" or "unary_expression")) && !assignment.Field("right")!.Descendants().Append(assignment.Field("right")!).Any(d => d.Text == name.Text)
            ? At(earlier, $"{name.Text} gets another value in the next statement, before anything reads this one. Remove it.")
            : null;
    }

    /// <summary>The value that a declaration or assignment gives the variable.</summary>
    private static TsNode? Value(TsNode statement, string name)
    {
        if (statement.Kind is "lexical_declaration" or "variable_declaration")
        {
            return statement.NamedChildren.LastOrDefault(d => d.Kind == "variable_declarator" && d.Field("name")?.Text == name)?.Field("value");
        }

        return statement.NamedChildren.FirstOrDefault() is { Kind: "assignment_expression" } first && first.Field("left")?.Text == name ? first.Field("right") : null;
    }
}
