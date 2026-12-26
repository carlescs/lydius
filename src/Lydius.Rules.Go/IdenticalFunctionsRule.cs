using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Functions with the same parameters and body as an earlier one, of at least two statements.
/// </summary>
[LydiusRule(
    "go/identical-functions",
    FindingKind.Sast,
    "Two functions that do the same",
    Severity.Low,
    "Functions with the same parameters and body as an earlier one, of at least two statements.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1041.html",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class IdenticalFunctionsRule() : GoNodeRule("function_declaration", "method_declaration")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        var body = node.Field("body");
        if (G.Statements(body).Count < 2 || body!.EndLine - body.StartLine < 3)
        {
            return null;
        }

        // Mocks of testify find what to answer by the name of the calling method.
        if (body.Descendants("call_expression").Any(c => G.Name(c) == "Called"))
        {
            return null;
        }

        var length = node.EndLine - node.StartLine;
        return node.Tree.Nodes(node.Kind).TakeWhile(f => !f.Equals(node)).FirstOrDefault(f => f.EndLine - f.StartLine == length && G.Same(f.Field("body"), body) && Signature(f) == Signature(node)) is { } same
            ? At(node.Field("name")!, $"This does the same as {same.Field("name")!.Text}. Call that one, or correct one of them.") : null;
    }

    /// <summary>Everything but the name; methods of two types are two functions, because Go cannot share them.</summary>
    private static string Signature(GoNode function) => $"{function.Field("receiver")?.Text}{function.Field("type_parameters")?.Text}{function.Field("parameters")?.Text}{function.Field("result")?.Text}";
}
