using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>return value;</c> in a constructor: <c>new</c> gives that object instead.
/// </summary>
[LydiusRule(
    "typescript/constructor-returns-value",
    FindingKind.Sast,
    "Constructor that returns a value",
    Severity.Medium,
    "return value; in a constructor: new gives that object instead.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6635",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ConstructorReturnsValueRule() : TypeScriptNodeRule("return_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.Any() && Calls.EnclosingFunction(node) is { Kind: "method_definition" } method && method.Field("name")?.Text == "constructor" ? At(node, "new gives this instead of the object. Use a static method that creates it.") : null;
}
