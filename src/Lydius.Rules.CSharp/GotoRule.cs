using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Jumps to a label (<c>goto case</c> and <c>goto default</c> are left out).
/// </summary>
[LydiusRule(
    "csharp/goto",
    FindingKind.Sast,
    "goto",
    Severity.Low,
    "Jumps to a label (goto case and goto default are left out).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-907",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class GotoRule : CSharpNodeRule<GotoStatementSyntax>
{
    protected override RuleMatch? Check(GotoStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.GotoStatement) ? At(node, "Use a loop, a method or an early return; jumps make the order of the code hard to follow.") : null;
}
