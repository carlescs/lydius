using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>} if (…)</c> on one line: it reads as <c>else if</c>, but always runs.
/// </summary>
[LydiusRule(
    "csharp/joined-conditionals",
    FindingKind.Sast,
    "if on the line that closes another",
    Severity.Medium,
    "} if (…) on one line: it reads as else if, but always runs.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3972",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class JoinedConditionalsRule : CSharpNodeRule<IfStatementSyntax>
{
    protected override RuleMatch? Check(IfStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is BlockSyntax block && block.Statements.IndexOf(node) is > 0 and var index && block.Statements[index - 1] is IfStatementSyntax { Statement: BlockSyntax or ExpressionStatementSyntax } previous
            && previous.GetLocation().GetLineSpan() is var before && before.EndLinePosition.Line == node.GetLocation().GetLineSpan().StartLinePosition.Line && before.StartLinePosition.Line != before.EndLinePosition.Line
            ? At(node, node.IfKeyword, "This reads as else if, but always runs. Put it on a new line, or add the else.")
            : null;
}
