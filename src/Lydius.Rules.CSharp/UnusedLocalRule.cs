using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Local variables that nothing reads after they are declared (discards and disposables are left out).
/// </summary>
[LydiusRule(
    "csharp/unused-local",
    FindingKind.Sast,
    "Unused local variable",
    Severity.Low,
    "Local variables that nothing reads after they are declared (discards and disposables are left out).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1481",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedLocalRule : CSharpNodeRule<VariableDeclaratorSyntax>
{
    protected override RuleMatch? Check(VariableDeclaratorSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Parent?.Parent is LocalDeclarationStatementSyntax { UsingKeyword.RawKind: 0 } statement && node.FirstAncestorOrSelf<MemberDeclarationSyntax>() is { } member
            && node.Identifier.ValueText is { Length: > 0 } name && name.Trim('_').Length > 0
            && !(member is GlobalStatementSyntax ? member.Parent! : member).DescendantTokens().Any(t => t.SpanStart > node.Identifier.SpanStart && t.IsKind(SyntaxKind.IdentifierToken) && t.ValueText == name)
            && !statement.Declaration.Type.IsKind(SyntaxKind.RefType))
        {
            return At(node, node.Identifier, $"Nothing uses {name}. Remove it.");
        }

        return null;
    }
}
