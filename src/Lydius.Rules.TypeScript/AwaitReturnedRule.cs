using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>return await</c> outside of a <c>try</c>: returning the promise does the same.
/// </summary>
[LydiusRule(
    "typescript/await-returned",
    FindingKind.Sast,
    "return await",
    Severity.Info,
    "return await outside of a try: returning the promise does the same.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4326",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class AwaitReturnedRule() : TypeScriptNodeRule("return_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault() is { Kind: "await_expression" } && !node.Ancestors().TakeWhile(a => !Calls.IsFunction(a)).Any(a => a.Kind == "try_statement") ? At(node, "Return the promise itself.") : null;
}
