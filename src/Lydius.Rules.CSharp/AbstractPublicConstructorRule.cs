using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Constructors on <c>abstract</c> classes can only be called by derived classes, so declaring them
/// <c>public</c> is misleading; use <c>protected</c> or <c>private protected</c> instead.
/// </summary>
[LydiusRule(
    "csharp/abstract-public-constructor",
    FindingKind.Sast,
    "Public constructor on abstract class",
    Severity.Low,
    "Public constructors on abstract classes, which should be protected or private protected.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3442",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class AbstractPublicConstructorRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var type in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (!type.Modifiers.Any(SyntaxKind.AbstractKeyword))
            {
                continue;
            }

            foreach (var ctor in type.Members.OfType<ConstructorDeclarationSyntax>())
            {
                if (!ctor.Modifiers.Any(SyntaxKind.StaticKeyword) &&
                    ctor.Modifiers.Any(SyntaxKind.PublicKeyword))
                {
                    yield return new RuleMatch(
                        ctor.ParameterList,
                        $"Change the visibility of abstract class '{type.Identifier.ValueText}' constructor from 'public' to 'protected' or 'private protected'.");
                }
            }
        }
    }
}
