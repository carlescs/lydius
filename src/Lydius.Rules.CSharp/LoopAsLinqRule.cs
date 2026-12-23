using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>foreach</c> whose whole body is an <c>if</c>: <c>Where</c> says so in the first line.
/// </summary>
[LydiusRule(
    "csharp/loop-as-linq",
    FindingKind.Sast,
    "Loop that only picks some elements",
    Severity.Info,
    "foreach whose whole body is an if: Where says so in the first line.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3267",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LoopAsLinqRule : CSharpNodeRule<ForEachStatementSyntax>
{
    protected override RuleMatch? Check(ForEachStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.Statements(node.Statement) is [IfStatementSyntax { Else: null } only] && !only.Condition.DescendantNodesAndSelf().Any(n => n is DeclarationPatternSyntax or AwaitExpressionSyntax or DeclarationExpressionSyntax) && !node.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword) ? At(only, "Put the condition in a Where on the collection.") : null;
}
