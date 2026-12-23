using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>charCodeAt</c> and <c>String.fromCharCode</c> see an emoji as two characters: <c>codePointAt</c> and
/// <c>fromCodePoint</c> see one.
/// </summary>
[LydiusRule(
    "typescript/char-code",
    FindingKind.Sast,
    "Character code that splits emoji",
    Severity.Info,
    "charCodeAt and String.fromCharCode see an emoji as two characters: codePointAt and fromCodePoint see one.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7758",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CharCodeRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "charCodeAt" || Ts.Callee(node) == "String.fromCharCode" ? At(node, "It sees an emoji as two characters. Use codePointAt and String.fromCodePoint.") : null;
}
