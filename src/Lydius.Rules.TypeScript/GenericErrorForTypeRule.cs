using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>if (typeof a !== 'string') throw new Error(…)</c>.
/// </summary>
[LydiusRule(
    "typescript/generic-error-for-type",
    FindingKind.Sast,
    "Error where a TypeError says more",
    Severity.Info,
    "if (typeof a !== 'string') throw new Error(…).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7786",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class GenericErrorForTypeRule() : TypeScriptNodeRule("throw_statement")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.NamedChildren.FirstOrDefault() is { Kind: "new_expression" } made && Ts.Callee(made) == "Error" && (node.Parent is { Kind: "statement_block" } block && Ts.Statements(block).Count == 1 ? block.Parent : node.Parent) is { Kind: "if_statement" } check && check.Field("condition") is { } condition && Ts.Inner(condition) is var test && IsTypeCheck(test))
        {
            return At(made, "Throw a TypeError, so that callers can tell it apart.");
        }

        return null;
    }

    private static bool IsTypeCheck(TsNode test) => test.Kind == "binary_expression" && (Ts.Op(test) is "!==" or "!=" && test.Field("left") is { Kind: "unary_expression" } left && Ts.Op(left) == "typeof" && test.Field("right")?.Text.Contains("undefined", StringComparison.Ordinal) == false || Ts.Op(test) is "||" or "&&" && test.Field("left") is { } a && test.Field("right") is { } b && IsTypeCheck(a) && IsTypeCheck(b))
        || test.Kind == "unary_expression" && Ts.Op(test) == "!" && test.Field("argument") is { Kind: "call_expression" } call && Ts.Callee(call) is "Array.isArray";
}
