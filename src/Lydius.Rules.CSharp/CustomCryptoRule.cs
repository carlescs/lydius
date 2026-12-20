using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes that implement a cryptographic algorithm themselves by deriving from <c>HashAlgorithm</c>,
/// <c>SymmetricAlgorithm</c>, <c>AsymmetricAlgorithm</c> or <c>KeyedHashAlgorithm</c> (CWE-327): home-made algorithms
/// have not had the scrutiny that standard ones get, and small mistakes break them. Use the implementations .NET
/// provides. Abstract classes (which only add an API) are left out.
/// </summary>
[LydiusRule(
    "csharp/custom-crypto",
    FindingKind.Sast,
    "Custom cryptographic algorithm",
    Severity.Medium,
    "Classes deriving from HashAlgorithm, SymmetricAlgorithm, AsymmetricAlgorithm or KeyedHashAlgorithm.",
    HelpUri = "https://cwe.mitre.org/data/definitions/327.html",
    Group = "Cryptography",
    IsSecurityHotspot = true)]
public sealed class CustomCryptoRule : ICSharpRule
{
    private static readonly string[] Algorithms =
    [
        "System.Security.Cryptography.HashAlgorithm", "System.Security.Cryptography.SymmetricAlgorithm",
        "System.Security.Cryptography.AsymmetricAlgorithm", "System.Security.Cryptography.KeyedHashAlgorithm",
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var type in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (type.Modifiers.Any(SyntaxKind.AbstractKeyword) || model.GetDeclaredSymbol(type, ct) is not { BaseType: { } baseType })
            {
                continue;
            }

            if (TypeRef.SelfAndBases(baseType).FirstOrDefault(t => t.IsResolved && t.IsAny(Algorithms)) is { Name.Length: > 0 } algorithm)
            {
                yield return new RuleMatch(
                    type,
                    $"'{type.Identifier.ValueText}' implements its own {algorithm.Name}: home-made cryptography has not had the scrutiny standard algorithms get, and small mistakes break it (CWE-327). Use an algorithm .NET provides (Aes, SHA256, HMACSHA256, RSA, ECDsa).",
                    Span: type.Identifier.Span);
            }
        }
    }
}
