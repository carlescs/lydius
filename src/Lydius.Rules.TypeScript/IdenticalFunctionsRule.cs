using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions of three lines or more whose body and parameters are the same as an earlier one's.
/// </summary>
[LydiusRule(
    "typescript/identical-functions",
    FindingKind.Sast,
    "Two functions with the same body",
    Severity.Low,
    "Functions of three lines or more whose body and parameters are the same as an earlier one's.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4144",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class IdenticalFunctionsRule() : TypeScriptNodeRule("function_declaration", "method_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("body") is { } body && body.EndLine - body.StartLine >= 3 && Ts.Statements(body).Count > 1 && node.Tree.Nodes("function_declaration", "method_definition").Where(f => f.StartIndex < node.StartIndex).FirstOrDefault(f => f.Field("body")?.Text is { } other && other.Length == body.Text.Length && other == body.Text && f.Field("parameters")?.Text == node.Field("parameters")?.Text) is { } same
            ? At(node.Field("name") ?? node, $"This does the same as {same.Field("name")?.Text}. Call one from the other, or fix the copy.")
            : null;
}
