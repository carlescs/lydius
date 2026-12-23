using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Statements after a brace-less <c>if</c>, <c>else</c> or loop that are indented like its body, but always run.
/// </summary>
[LydiusRule(
    "csharp/misleading-indentation",
    FindingKind.Sast,
    "Indentation that promises more than the braces do",
    Severity.Medium,
    "Statements after a brace-less if, else or loop that are indented like its body, but always run.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2681",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class MisleadingIndentationRule : CSharpNodeRule<StatementSyntax>
{
    protected override RuleMatch? Check(StatementSyntax node, SemanticModel model, CancellationToken ct)
    {
        var body = node switch
        {
            IfStatementSyntax { Else: { Statement: not IfStatementSyntax } final } => final.Statement,
            IfStatementSyntax { Else: null } branch => branch.Statement,
            ForStatementSyntax loop => loop.Statement,
            CommonForEachStatementSyntax loop => loop.Statement,
            WhileStatementSyntax loop => loop.Statement,
            _ => null,
        };
        if (body is null or BlockSyntax || node.Parent is not BlockSyntax block)
        {
            return null;
        }

        var index = block.Statements.IndexOf(node);
        if (index < 0 || index + 1 >= block.Statements.Count)
        {
            return null;
        }

        var next = block.Statements[index + 1];
        var (own, inner, after) = (Start(node), Start(body), Start(next));
        return inner.Line > own.Line && inner.Character > own.Character && after.Character == inner.Character && after.Line == body.GetLocation().GetLineSpan().EndLinePosition.Line + 1
            ? At(next, "This is indented like the body above, but always runs. Add braces, or fix the indentation.")
            : null;
    }

    private static Microsoft.CodeAnalysis.Text.LinePosition Start(SyntaxNode node) => node.GetLocation().GetLineSpan().StartLinePosition;
}
