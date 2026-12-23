using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions and methods without statements or a comment (constructors with parameter properties are left out).
/// </summary>
[LydiusRule(
    "typescript/empty-function",
    FindingKind.Sast,
    "Empty function",
    Severity.Low,
    "Functions and methods without statements or a comment (constructors with parameter properties are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1186",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EmptyFunctionRule() : TypeScriptNodeRule("function_declaration", "function_expression", "method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("body") is { Kind: "statement_block" } body && !body.NamedChildren.Any() && !Ts.Parameters(node).Exists(p => p.NamedChildren.Any(c => c.Kind == "accessibility_modifier")) ? At(node.Field("name") ?? node, "Nothing happens here. Fill it, remove it, or say why in a comment.") : null;
}
