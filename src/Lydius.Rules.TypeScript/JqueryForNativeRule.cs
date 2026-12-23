using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>$.trim</c>, <c>$.isArray</c>, <c>$.parseJSON</c>, <c>$.now</c> and others, which jQuery itself deprecated.
/// </summary>
[LydiusRule(
    "typescript/jquery-for-native",
    FindingKind.Sast,
    "jQuery for what JavaScript has",
    Severity.Info,
    "$.trim, $.isArray, $.parseJSON, $.now and others, which jQuery itself deprecated.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9144",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class JqueryForNativeRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.Receiver(node) is { Kind: "identifier", Text: "$" or "jQuery" } && Calls.CalleeName(node) is ("trim" or "isArray" or "parseJSON" or "now" or "isFunction" or "isNumeric" or "inArray" or "type" or "proxy" or "each" or "map" or "grep" or "makeArray") and var name ? At(node, $"JavaScript has {name} itself.") : null;
}
