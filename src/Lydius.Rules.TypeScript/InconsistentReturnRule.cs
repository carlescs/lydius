using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions with both <c>return value;</c> and <c>return;</c>.
/// </summary>
[LydiusRule(
    "typescript/inconsistent-return",
    FindingKind.Sast,
    "Function that returns a value only sometimes",
    Severity.Low,
    "Functions with both return value; and return;.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3801",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class InconsistentReturnRule() : TypeScriptNodeRule("function_declaration", "function_expression", "arrow_function", "method_definition")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("body") is not { Kind: "statement_block" } body || node.Field("return_type")?.Text is { } type && (type.Contains("undefined", StringComparison.Ordinal) || type.Contains("void", StringComparison.Ordinal) || type.Contains("any", StringComparison.Ordinal) || type.Contains("unknown", StringComparison.Ordinal)))
        {
            return null;
        }

        var returns = Ts.Own(body).Where(n => n.Kind == "return_statement").ToList();
        var values = returns.Where(r => r.NamedChildren.Any(c => c.Kind != "comment")).ToList();

        // return f(); in a function that returns nothing is a short way to call and leave.
        return values.Count > 0 && values.Count < returns.Count && values.Exists(v => v.NamedChildren.First().Kind is not ("call_expression" or "await_expression" or "unary_expression" or "undefined" or "identifier"))
            ? At(returns.First(r => !r.NamedChildren.Any()), "Other returns of this function give a value. Return undefined here if that is meant.")
            : null;
    }
}
