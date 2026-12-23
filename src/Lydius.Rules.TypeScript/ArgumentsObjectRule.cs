using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>arguments</c> in a function that could declare rest parameters.
/// </summary>
[LydiusRule(
    "typescript/arguments-object",
    FindingKind.Sast,
    "arguments",
    Severity.Low,
    "arguments in a function that could declare rest parameters.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3513",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ArgumentsObjectRule() : TypeScriptNodeRule("identifier")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Text == "arguments" && node.Parent is { Kind: not ("required_parameter" or "formal_parameters") } parent && !(parent.Kind == "member_expression" && parent.Field("property")?.Text is "callee" or "caller" or "length") && Calls.EnclosingFunction(node) is { } function && !(parent.Kind == "arguments" && parent.Parent is { } call && Calls.CalleeName(call) == "apply")
            && !Ts.Parameters(function).Exists(p => Ts.ParameterName(p) == "arguments")
            ? At(node, "Declare ...args, which is a real array and shows in the signature.")
            : null;
}
