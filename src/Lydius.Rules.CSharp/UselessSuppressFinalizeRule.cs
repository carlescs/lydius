using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>GC.SuppressFinalize(this)</c> in a sealed class without a finalizer, and outside <c>Dispose</c>.
/// </summary>
[LydiusRule(
    "csharp/useless-suppress-finalize",
    FindingKind.Sast,
    "GC.SuppressFinalize without a finalizer",
    Severity.Info,
    "GC.SuppressFinalize(this) in a sealed class without a finalizer, and outside Dispose.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3234",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessSuppressFinalizeRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Expression.ToString() is "GC.SuppressFinalize" or "System.GC.SuppressFinalize" && node.FirstAncestorOrSelf<TypeDeclarationSyntax>() is { } type)
        {
            if (type.Has(SyntaxKind.SealedKeyword) && !Facts.IsPartial(type) && !type.Members.OfType<DestructorDeclarationSyntax>().Any() && type.BaseList?.Types.All(t => t.Type.ToString() is ['I', >= 'A' and <= 'Z', ..] or "System.IDisposable") != false)
            {
                return At(node, "This class has no finalizer. Remove the call.");
            }

            return node.FirstAncestorOrSelf<MethodDeclarationSyntax>() is not { Identifier.ValueText: "Dispose" or "DisposeAsync" or "Close" } ? At(node, "Outside Dispose this leaks what the finalizer frees. Remove the call.") : null;
        }

        return null;
    }
}
