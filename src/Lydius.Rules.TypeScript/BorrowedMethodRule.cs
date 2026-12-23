using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>[].slice.call(a)</c> and <c>{}.hasOwnProperty.call(a, b)</c> make a value to read its method.
/// </summary>
[LydiusRule(
    "typescript/borrowed-method",
    FindingKind.Sast,
    "Method borrowed from an empty value",
    Severity.Info,
    "[].slice.call(a) and {}.hasOwnProperty.call(a, b) make a value to read its method.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7774",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class BorrowedMethodRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) is { } callee && (callee.StartsWith("[].", StringComparison.Ordinal) || callee.StartsWith("{}.", StringComparison.Ordinal) || callee.StartsWith("({}).", StringComparison.Ordinal)) && (callee.EndsWith(".call", StringComparison.Ordinal) || callee.EndsWith(".apply", StringComparison.Ordinal)) && !callee.Contains("concat", StringComparison.Ordinal) ? At(node, "Take it from the prototype: Array.prototype.slice.call(…), or use Array.from and Object.hasOwn.") : null;
}
