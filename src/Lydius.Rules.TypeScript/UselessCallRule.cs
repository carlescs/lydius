using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>f.call(undefined, a)</c> and <c>a.b.call(a, c)</c>, which are <c>f(a)</c> and <c>a.b(c)</c>.
/// </summary>
[LydiusRule(
    "typescript/useless-call",
    FindingKind.Sast,
    "call or apply that is not needed",
    Severity.Info,
    "f.call(undefined, a) and a.b.call(a, c), which are f(a) and a.b(c).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6676",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessCallRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "call" && Ts.Args(node) is [var self, ..] && Calls.Receiver(node) is { } function && (function.Kind == "identifier" && Ts.IsNullish(self) || function.Kind == "member_expression" && function.Field("object") is { } owner && Ts.Same(owner, self) && Ts.IsPure(owner)) ? At(node, "Call the function itself.") : null;
}
