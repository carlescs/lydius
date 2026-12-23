using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>await</c> before a literal, array, object, comparison or <c>new Map()</c>.
/// </summary>
[LydiusRule(
    "typescript/await-on-value",
    FindingKind.Sast,
    "await on something that is not a promise",
    Severity.Low,
    "await before a literal, array, object, comparison or new Map().",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4123",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class AwaitOnValueRule() : TypeScriptNodeRule("await_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.NamedChildren.FirstOrDefault() is { } value && Ts.Inner(value) is { } inner && (inner.Kind is "number" or "string" or "array" or "object" or "template_string" or "true" or "false" or "null" or "arrow_function" or "undefined" || inner.Kind == "binary_expression" && Ts.Op(inner) is not ("??" or "||" or "&&")))
        {
            return At(node, inner.Kind == "array" ? "An array of promises is not awaited this way. Use Promise.all." : "There is nothing to wait for. Remove await.");
        }

        return null;
    }
}
