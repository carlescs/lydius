using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Constructors that hand <c>this</c> to another object, which can use it before it is complete.
/// </summary>
[LydiusRule(
    "csharp/this-escapes-constructor",
    FindingKind.Sast,
    "this passed on from a constructor",
    Severity.Medium,
    "Constructors that hand this to another object, which can use it before it is complete.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3366",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ThisEscapesConstructorRule : CSharpNodeRule<ThisExpressionSyntax>
{
    protected override RuleMatch? Check(ThisExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax } or AssignmentExpressionSyntax { Left: MemberAccessExpressionSyntax { Expression: not ThisExpressionSyntax } }
            && node.Ancestors().FirstOrDefault(a => a is MemberDeclarationSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax) is ConstructorDeclarationSyntax { Parent: ClassDeclarationSyntax type } && !type.Has(SyntaxKind.SealedKeyword)
            ? At(node, "Others can use this object before its constructor ends. Hand it over after construction, for example in a factory method.")
            : null;
}
