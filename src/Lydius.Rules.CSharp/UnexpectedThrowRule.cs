using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Equals</c>, <c>GetHashCode</c>, <c>ToString</c>, <c>Dispose</c>, static constructors, <c>==</c>, <c>!=</c> and
/// implicit conversions that throw.
/// </summary>
[LydiusRule(
    "csharp/unexpected-throw",
    FindingKind.Sast,
    "Exception thrown where nobody expects one",
    Severity.Medium,
    "Equals, GetHashCode, ToString, Dispose, static constructors, ==, != and implicit conversions that throw.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3877",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class UnexpectedThrowRule : CSharpNodeRule<ThrowStatementSyntax>
{
    protected override RuleMatch? Check(ThrowStatementSyntax node, SemanticModel model, CancellationToken ct)
    {
        var member = node.Ancestors().FirstOrDefault(a => a is MemberDeclarationSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or CatchClauseSyntax);
        var name = member switch
        {
            MethodDeclarationSyntax { Identifier.ValueText: "Equals" or "GetHashCode" or "ToString" } method when method.Has(SyntaxKind.OverrideKeyword) => method.Identifier.ValueText,
            MethodDeclarationSyntax { Identifier.ValueText: "Dispose" } => "Dispose",
            ConstructorDeclarationSyntax constructor when constructor.Has(SyntaxKind.StaticKeyword) => "A static constructor",
            OperatorDeclarationSyntax { OperatorToken.RawKind: (int)SyntaxKind.EqualsEqualsToken or (int)SyntaxKind.ExclamationEqualsToken } op => "Operator " + op.OperatorToken.ValueText,
            ConversionOperatorDeclarationSyntax { ImplicitOrExplicitKeyword.RawKind: (int)SyntaxKind.ImplicitKeyword } => "An implicit conversion",
            _ => null,
        };
        return name is not null && node.Expression is ObjectCreationExpressionSyntax { Type: var type } && Expressions.NameOf(type) is not ("NotImplementedException" or "NotSupportedException" or "PlatformNotSupportedException")
            ? At(node, $"{name} should not throw: the runtime and collections call it where nothing handles exceptions.")
            : null;
    }
}
