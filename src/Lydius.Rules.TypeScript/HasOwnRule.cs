using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>Object.prototype.hasOwnProperty.call(a, b)</c> and <c>a.hasOwnProperty(b)</c>, which an object can override.
/// </summary>
[LydiusRule(
    "typescript/has-own",
    FindingKind.Sast,
    "hasOwnProperty called on the object or its prototype",
    Severity.Info,
    "Object.prototype.hasOwnProperty.call(a, b) and a.hasOwnProperty(b), which an object can override.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6653",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class HasOwnRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) is "Object.prototype.hasOwnProperty.call" or "{}.hasOwnProperty.call" || Calls.CalleeName(node) == "hasOwnProperty" && Calls.Receiver(node) is { Kind: not "super" } && Ts.Args(node).Count == 1 ? At(node, "Write Object.hasOwn(object, name).") : null;
}
