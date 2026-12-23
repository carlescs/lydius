using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes with only private constructors that never create themselves and have no static members: nothing can use
/// them.
/// </summary>
[LydiusRule(
    "csharp/uninstantiable-class",
    FindingKind.Sast,
    "Class that cannot be created",
    Severity.Low,
    "Classes with only private constructors that never create themselves and have no static members: nothing can use them.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3453",
    Group = "Reliability")]
public sealed class UninstantiableClassRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        var constructors = node.Members.OfType<ConstructorDeclarationSyntax>().Where(c => !c.Has(SyntaxKind.StaticKeyword)).ToList();
        return constructors.Count > 0 && constructors.All(Facts.IsPrivate) && !Facts.IsPartial(node)
            && !node.Members.Any(m => m.Has(SyntaxKind.StaticKeyword) || m.Has(SyntaxKind.ConstKeyword) || m is BaseTypeDeclarationSyntax)
            && node.AttributeLists.Count == 0 && constructors.All(c => c.AttributeLists.Count == 0)
            && !node.DescendantNodes().OfType<BaseObjectCreationExpressionSyntax>().Any(n => SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(n, ct).Type, model.GetDeclaredSymbol(node, ct)))
            && node.Parent is not TypeDeclarationSyntax
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} has only private constructors and never creates itself, so nobody can use it. Make a constructor accessible, or remove the class.")
            : null;
    }
}
