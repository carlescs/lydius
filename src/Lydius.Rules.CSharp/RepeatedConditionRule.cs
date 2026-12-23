using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Two <c>if</c> statements in a row with the same condition, when the first changes nothing the condition reads.
/// </summary>
[LydiusRule(
    "csharp/repeated-condition",
    FindingKind.Sast,
    "Same condition checked twice in a row",
    Severity.Low,
    "Two if statements in a row with the same condition, when the first changes nothing the condition reads.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2760",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RepeatedConditionRule : CSharpNodeRule<IfStatementSyntax>
{
    protected override RuleMatch? Check(IfStatementSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Parent is not BlockSyntax block || block.Statements.IndexOf(node) is var index && index < 1 || block.Statements[index - 1] is not IfStatementSyntax { Else: null } previous
            || !Expressions.AreSame(previous.Condition, node.Condition) || !Expressions.IsSideEffectFree(node.Condition))
        {
            return null;
        }

        // Any write or call in the first branch may change what the condition reads.
        var read = node.Condition.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Select(n => n.Identifier.ValueText).ToHashSet(StringComparer.Ordinal);
        return node.Condition.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().All(n => model.GetSymbolInfo(n, ct).Symbol is ILocalSymbol or IParameterSymbol)
            && !previous.Statement.DescendantNodes().OfType<IdentifierNameSyntax>().Any(n => read.Contains(n.Identifier.ValueText) && Facts.IsWritten(n))
            ? At(node.Condition, "This is the condition of the if above. Put both in one if, or fix the copy.")
            : null;
    }
}
