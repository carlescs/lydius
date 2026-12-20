using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Non-virtual, non-override methods with an empty body and no comment explaining why are usually unfinished
/// implementations. Virtual, override, abstract and partial methods are excluded because empty no-ops can be
/// intentional extension points or interface implementations.
/// </summary>
[LydiusRule(
    "csharp/empty-method",
    FindingKind.Sast,
    "Empty method",
    Severity.Low,
    "Methods with an empty body and no comment explaining why.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1186",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class EmptyMethodRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (method.Body is not { Statements.Count: 0 } body || HasComment(body) || IsAllowedEmpty(method, model, ct))
            {
                continue;
            }

            yield return new RuleMatch(
                method.ParameterList,
                $"Method '{method.Identifier.ValueText}' has an empty body. Implement it, throw NotSupportedException/NotImplementedException, or add a comment explaining why it is empty.");
        }
    }

    private static bool IsAllowedEmpty(MethodDeclarationSyntax method, SemanticModel model, CancellationToken ct)
    {
        if (method.ExplicitInterfaceSpecifier is not null)
        {
            return true;
        }

        if (method.Modifiers.Any(m => m.Kind() is SyntaxKind.VirtualKeyword
            or SyntaxKind.OverrideKeyword
            or SyntaxKind.AbstractKeyword
            or SyntaxKind.PartialKeyword
            or SyntaxKind.ExternKeyword))
        {
            return true;
        }

        if (model.GetDeclaredSymbol(method, ct) is { } symbol && ImplementsInterface(symbol))
        {
            return true;
        }

        return false;
    }

    private static bool ImplementsInterface(IMethodSymbol method)
    {
        foreach (var iface in method.ContainingType.AllInterfaces)
        {
            foreach (var member in iface.GetMembers().OfType<IMethodSymbol>())
            {
                if (SymbolEqualityComparer.Default.Equals(method.ContainingType.FindImplementationForInterfaceMember(member), method))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool HasComment(BlockSyntax block) =>
        block.OpenBraceToken.TrailingTrivia.Concat(block.CloseBraceToken.LeadingTrivia)
            .Any(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia));
}
