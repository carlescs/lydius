using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>items.FirstOrDefault()!</c>: <c>First()</c> fails here with a clear message, this fails later with a
/// <c>NullReferenceException</c>.
/// </summary>
[LydiusRule(
    "csharp/forgiven-default",
    FindingKind.Sast,
    "FirstOrDefault that is expected to find something",
    Severity.Low,
    "items.FirstOrDefault()!: First() fails here with a clear message, this fails later with a NullReferenceException.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-7130",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ForgivenDefaultRule : CSharpNodeRule<PostfixUnaryExpressionSyntax>
{
    protected override RuleMatch? Check(PostfixUnaryExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.SuppressNullableWarningExpression) && node.Operand is InvocationExpressionSyntax call && Facts.CalledName(call) is ("FirstOrDefault" or "SingleOrDefault" or "LastOrDefault") and var name && call.Expression is MemberAccessExpressionSyntax && node.Parent is MemberAccessExpressionSyntax or ElementAccessExpressionSyntax ? At(node, $"Use {name[..^9]}, which fails here with a clear message.") : null;
}
