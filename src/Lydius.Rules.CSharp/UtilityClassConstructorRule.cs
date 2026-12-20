using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Non-abstract classes that contain only <c>static</c> members and have no base class or implemented
/// interfaces should be declared <c>static</c> (or have a <c>private</c> constructor) so callers cannot
/// instantiate them.
/// </summary>
[LydiusRule(
    "csharp/utility-class-constructor",
    FindingKind.Sast,
    "Utility class should not have public constructor",
    Severity.Low,
    "Non-static classes with only static members that still expose a public constructor.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1118",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class UtilityClassConstructorRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var type in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (!IsUtilityClassCandidate(type))
            {
                continue;
            }

            if (HasNonStaticNonCtorMember(type) || HasPrivateOrProtectedCtor(type))
            {
                continue;
            }

            yield return new RuleMatch(
                type,
                $"Make utility class '{type.Identifier.ValueText}' static or add a private constructor so it cannot be instantiated.");
        }
    }

    private static bool IsUtilityClassCandidate(ClassDeclarationSyntax type) =>
        !type.Modifiers.Any(m => m.Kind() is SyntaxKind.StaticKeyword or SyntaxKind.AbstractKeyword or SyntaxKind.PartialKeyword) &&
        type.BaseList is null &&
        type.Members.Count > 0;

    private static bool HasNonStaticNonCtorMember(ClassDeclarationSyntax type)
    {
        var hasStaticMember = false;
        foreach (var member in type.Members)
        {
            if (member is ConstructorDeclarationSyntax)
            {
                continue;
            }

            if (member is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)
            {
                continue;
            }

            if (!HasStaticOrConstModifier(member))
            {
                return true;
            }

            hasStaticMember = true;
        }

        return !hasStaticMember;
    }

    private static bool HasStaticOrConstModifier(MemberDeclarationSyntax member) =>
        member.Modifiers.Any(m => m.Kind() is SyntaxKind.StaticKeyword or SyntaxKind.ConstKeyword);

    private static bool HasPrivateOrProtectedCtor(ClassDeclarationSyntax type)
    {
        var ctors = type.Members.OfType<ConstructorDeclarationSyntax>()
            .Where(c => !c.Modifiers.Any(SyntaxKind.StaticKeyword))
            .ToList();
        if (ctors.Count == 0)
        {
            return false;
        }

        return ctors.All(c => c.Modifiers.Any(m => m.Kind() is SyntaxKind.PrivateKeyword or SyntaxKind.ProtectedKeyword));
    }
}
