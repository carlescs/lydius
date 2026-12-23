using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Numbers other than -1, 0, 1, 2, 10 and 100 in the middle of the code, where a constant would say what they mean.
/// </summary>
[LydiusRule(
    "csharp/magic-number",
    FindingKind.Sast,
    "Number without a name",
    Severity.Info,
    "Numbers other than -1, 0, 1, 2, 10 and 100 in the middle of the code, where a constant would say what they mean.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-109",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MagicNumberRule : CSharpNodeRule<LiteralExpressionSyntax>
{
    protected override RuleMatch? Check(LiteralExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.NumericLiteralExpression) && node.Token.ValueText is not ("0" or "1" or "2" or "10" or "100") && node.Parent is BinaryExpressionSyntax or ArgumentSyntax { NameColon: null } or ReturnStatementSyntax && !Facts.IsInTest(node)
            && !node.Ancestors().Any(a => a is EnumMemberDeclarationSyntax or AttributeSyntax or FieldDeclarationSyntax or LocalDeclarationStatementSyntax { IsConst: true } || a is MethodDeclarationSyntax { Identifier.ValueText: "GetHashCode" }) ? At(node, $"What is {node.Token.Text}? Give it a name.") : null;
}
