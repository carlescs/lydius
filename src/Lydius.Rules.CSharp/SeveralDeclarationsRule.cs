using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Declarations of two or more variables or fields at once (<c>int a, b;</c>), other than in a <c>for</c>.
/// </summary>
[LydiusRule(
    "csharp/several-declarations",
    FindingKind.Sast,
    "Several variables in one declaration",
    Severity.Info,
    "Declarations of two or more variables or fields at once (int a, b;), other than in a for.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1659",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SeveralDeclarationsRule : CSharpNodeRule<VariableDeclarationSyntax>
{
    protected override RuleMatch? Check(VariableDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Variables.Count > 1 && node.Parent is LocalDeclarationStatementSyntax or BaseFieldDeclarationSyntax ? At(node.Variables[1], "Declare each variable on its own line.") : null;
}
