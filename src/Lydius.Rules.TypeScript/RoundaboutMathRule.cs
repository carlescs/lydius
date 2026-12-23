using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>Math.sqrt(a * a + b * b)</c> (<c>Math.hypot</c>), <c>Math.log(a) / Math.LN10</c> (<c>Math.log10</c>) and
/// <c>Math.log(a) * Math.LOG2E</c> (<c>Math.log2</c>).
/// </summary>
[LydiusRule(
    "typescript/roundabout-math",
    FindingKind.Sast,
    "Formula that Math already has",
    Severity.Info,
    "Math.sqrt(a * a + b * b) (Math.hypot), Math.log(a) / Math.LN10 (Math.log10) and Math.log(a) * Math.LOG2E (Math.log2).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7769",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RoundaboutMathRule() : TypeScriptNodeRule("call_expression", "binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Kind == "call_expression")
        {
            return Ts.Callee(node) == "Math.sqrt" && Ts.Args(node) is [{ Kind: "binary_expression" } sum] && Ts.Op(sum) == "+" && IsSquare(sum.Field("left")) && IsSquare(sum.Field("right")) ? At(node, "Use Math.hypot, which does not overflow.") : null;
        }

        return node.Field("left") is { Kind: "call_expression" } log && Ts.Callee(log) == "Math.log" && (Ts.Op(node), node.Field("right")?.Text) switch { ("/", "Math.LN10") or ("*", "Math.LOG10E") => "Math.log10", ("/", "Math.LN2") or ("*", "Math.LOG2E") => "Math.log2", _ => null } is { } better ? At(node, $"Use {better}, which is exact for powers.") : null;
    }

    private static bool IsSquare(TsNode? node) => node is { Kind: "binary_expression" } && (Ts.Op(node) == "*" && Ts.Same(node.Field("left"), node.Field("right")) || Ts.Op(node) == "**" && node.Field("right")?.Text == "2" || Ts.Op(node) == "+" && IsSquare(node.Field("left")) && IsSquare(node.Field("right")));
}
