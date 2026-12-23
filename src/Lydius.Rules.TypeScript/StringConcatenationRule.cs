using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>'Hello ' + name + '!'</c> instead of a template literal.
/// </summary>
[LydiusRule(
    "typescript/string-concatenation",
    FindingKind.Sast,
    "Text joined with +",
    Severity.Info,
    "'Hello ' + name + '!' instead of a template literal.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3512",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class StringConcatenationRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) == "+" && node.Parent is not { Kind: "binary_expression" } && Parts(node) is { Count: > 2 } parts && parts.Exists(p => p.Kind == "string") && parts.Exists(p => !Ts.IsLiteral(p)) ? At(node, "A template literal reads better: `Hello ${name}!`.") : null;

    private static List<TsNode> Parts(TsNode node) => node.Kind == "binary_expression" && Ts.Op(node) == "+" ? [.. Parts(node.Field("left")!), .. Parts(node.Field("right")!)] : [node];
}
