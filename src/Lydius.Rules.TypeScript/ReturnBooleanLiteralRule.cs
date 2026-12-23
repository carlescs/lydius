using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>if (condition) return true; else return false;</c>: return the condition.
/// </summary>
[LydiusRule(
    "typescript/return-boolean-literal",
    FindingKind.Sast,
    "if that returns true or false",
    Severity.Info,
    "if (condition) return true; else return false;: return the condition.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1126",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ReturnBooleanLiteralRule() : TypeScriptNodeRule("if_statement")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Returned(Ts.Only(node.Field("consequence"))) is { } first && node.Parent?.Kind != "else_clause" && Otherwise(node) is { } second && first != second)
        {
            return At(node, "Return the condition itself (with !! or Boolean() when it is not a boolean).");
        }

        return null;
    }

    private static string? Returned(TsNode? statement) => statement is { Kind: "return_statement" } && statement.NamedChildren.FirstOrDefault() is { Kind: "true" or "false" } value ? value.Kind : null;

    /// <summary>What is returned when the condition is false: by the else branch, or by the next statement.</summary>
    private static string? Otherwise(TsNode node)
    {
        if (node.Field("alternative") is { } other)
        {
            return Returned(Ts.Only(other.NamedChildren.FirstOrDefault()));
        }

        return Ts.Sibling(node, -1)?.Kind != "if_statement" ? Returned(Ts.Sibling(node, 1)) : null;
    }
}
