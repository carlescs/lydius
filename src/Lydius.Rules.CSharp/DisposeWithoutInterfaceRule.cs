using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Public <c>Dispose()</c> methods of types that do not implement <c>IDisposable</c>: <c>using</c> does not call
/// them.
/// </summary>
[LydiusRule(
    "csharp/dispose-without-interface",
    FindingKind.Sast,
    "Dispose method without IDisposable",
    Severity.Low,
    "Public Dispose() methods of types that do not implement IDisposable: using does not call them.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2953",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class DisposeWithoutInterfaceRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node is { Identifier.ValueText: "Dispose", ParameterList.Parameters.Count: 0 } && node.Has(SyntaxKind.PublicKeyword) && !node.Has(SyntaxKind.OverrideKeyword) && node.ReturnType.ToString() == "void"
            && node.Parent is TypeDeclarationSyntax type and not InterfaceDeclarationSyntax && !Facts.IsPartial(type) && !type.Modifiers.Any(SyntaxKind.RefKeyword)
            && model.GetDeclaredSymbol(type, ct) is { } symbol && !Facts.IsOrDerives(symbol, "System.IDisposable") && !HasUnresolvedBase(symbol)
            ? At(node, node.Identifier, $"{type.Identifier.ValueText} is not IDisposable, so using does not call this. Implement the interface, or rename the method.")
            : null;

    private static bool HasUnresolvedBase(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.TypeKind == TypeKind.Error || current.Interfaces.Any(i => i.TypeKind == TypeKind.Error))
            {
                return true;
            }
        }

        return false;
    }
}
