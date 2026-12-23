using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Constructors that call a virtual or abstract method of their own class: the override runs before the derived
/// class's constructor.
/// </summary>
[LydiusRule(
    "csharp/virtual-call-in-constructor",
    FindingKind.Sast,
    "Overridable method called in a constructor",
    Severity.Medium,
    "Constructors that call a virtual or abstract method of their own class: the override runs before the derived class's constructor.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1699",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class VirtualCallInConstructorRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Expression is IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax }
            && node.Ancestors().FirstOrDefault(a => a is MemberDeclarationSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax) is ConstructorDeclarationSyntax { Parent: ClassDeclarationSyntax type } constructor
            && !type.Has(SyntaxKind.SealedKeyword) && !constructor.Has(SyntaxKind.StaticKeyword)
            && Facts.Method(node, model, ct) is { IsStatic: false, IsSealed: false } method && (method.IsVirtual || method.IsAbstract || method.IsOverride)
            ? At(node, $"{method.Name} can be overridden, and the override would run before its class is constructed. Call it later, or make it non-virtual.")
            : null;
}
