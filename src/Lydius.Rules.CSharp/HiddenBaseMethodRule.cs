using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// A private method with the signature of a public one of the base class, and a method whose parameters are more
/// general: calls that meant the base method end up here.
/// </summary>
[LydiusRule(
    "csharp/hidden-base-method",
    FindingKind.Sast,
    "Method that hides one of its base class",
    Severity.Low,
    "A private method with the signature of a public one of the base class, and a method whose parameters are more general: calls that meant the base method end up here.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4015",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class HiddenBaseMethodRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Has(SyntaxKind.OverrideKeyword) || node.Has(SyntaxKind.StaticKeyword) || node.ParameterList.Parameters.Count == 0 && !Facts.IsPrivate(node) || model.GetDeclaredSymbol(node, ct) is not { ContainingType.BaseType: { } first } method)
        {
            return null;
        }

        for (var parent = first; parent is { SpecialType: SpecialType.None }; parent = parent.BaseType)
        {
            foreach (var other in parent.GetMembers(method.Name).OfType<IMethodSymbol>().Where(o => o.DeclaredAccessibility == Accessibility.Public && !o.IsStatic && o.Parameters.Length == method.Parameters.Length && o.Arity == method.Arity))
            {
                var pairs = method.Parameters.Zip(other.Parameters).ToList();
                var same = pairs.TrueForAll(p => SymbolEqualityComparer.Default.Equals(p.First.Type, p.Second.Type));
                if (same && method.DeclaredAccessibility == Accessibility.Private || !same && method.DeclaredAccessibility == Accessibility.Public && pairs.TrueForAll(p => IsBase(p.First.Type, p.Second.Type)))
                {
                    return At(node, node.Identifier, $"It hides {parent.Name}.{other.Name}, so calls meant for that one end up here or stop compiling. Give it another name.");
                }
            }
        }

        return null;
    }

    private static bool IsBase(ITypeSymbol general, ITypeSymbol special)
    {
        for (var type = special; type is not null; type = type.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(type, general))
            {
                return true;
            }
        }

        return false;
    }
}
