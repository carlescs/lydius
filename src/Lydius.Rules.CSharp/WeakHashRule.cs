using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>MD5 and SHA-1: <c>MD5.Create()</c>, <c>SHA1.HashData(…)</c>, <c>new SHA1Managed()</c>, <c>HashAlgorithmName.MD5</c>, <c>CryptoConfig.CreateFromName("MD5")</c>.</summary>
[LydiusRule(
    "csharp/weak-hash",
    FindingKind.Sast,
    "Weak hash algorithm",
    Severity.Medium,
    "MD5 and SHA-1, which are broken for security purposes.",
    HelpUri = "https://cwe.mitre.org/data/definitions/328.html",
    Group = "Cryptography",
    IsSecurityHotspot = true)]
public sealed class WeakHashRule : ICSharpRule
{
    private const string Crypto = "System.Security.Cryptography.";

    private static readonly Dictionary<string, string> Algorithms = new(StringComparer.Ordinal)
    {
        [Crypto + "MD5"] = "MD5",
        [Crypto + "SHA1"] = "SHA-1",
        [Crypto + "MD5CryptoServiceProvider"] = "MD5",
        [Crypto + "MD5Cng"] = "MD5",
        [Crypto + "SHA1Managed"] = "SHA-1",
        [Crypto + "SHA1CryptoServiceProvider"] = "SHA-1",
        [Crypto + "SHA1Cng"] = "SHA-1",
    };

    private static readonly Dictionary<string, string> AlgorithmNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["MD5"] = "MD5",
        ["System.Security.Cryptography.MD5"] = "MD5",
        ["SHA1"] = "SHA-1",
        ["SHA"] = "SHA-1",
        ["System.Security.Cryptography.SHA1"] = "SHA-1",
    };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            var algorithm = node switch
            {
                InvocationExpressionSyntax invocation => FromCall(invocation, model, ct),
                BaseObjectCreationExpressionSyntax creation => FromType(model.GetTypeInfo(creation, ct).Type),
                MemberAccessExpressionSyntax access when access.Parent is not InvocationExpressionSyntax => FromAlgorithmName(access, model, ct),
                _ => null,
            };

            if (algorithm is not null)
            {
                yield return new RuleMatch(node, $"{algorithm} is a broken hash algorithm (CWE-328). Use SHA-256 or stronger; for passwords, use a password hasher (PBKDF2, Argon2, bcrypt).");
            }
        }
    }

    private static string? FromCall(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (CallTarget.Of(invocation, model, ct) is not { } call || call.ContainingType is not { } type)
        {
            return null;
        }

        // MD5.Create(), SHA1.HashData(…), MD5.HashDataAsync(…), SHA1.TryHashData(…)
        if (call.Name is "Create" or "HashData" or "HashDataAsync" or "TryHashData"
            && Algorithms.FirstOrDefault(a => type.Is(a.Key)).Value is { } direct
            && (call.Name != "Create" || invocation.ArgumentList.Arguments.Count == 0))
        {
            return direct;
        }

        // HashAlgorithm.Create("MD5"), CryptoConfig.CreateFromName("SHA1"), MD5.Create("MD5")
        return call.Name is "Create" or "CreateFromName" && IsFactory(type) && ConstantName(invocation, model, ct) is { } name
            ? AlgorithmNames.GetValueOrDefault(name)
            : null;
    }

    private static bool IsFactory(TypeRef type) =>
        type.Is(Crypto + "HashAlgorithm") || type.Is(Crypto + "CryptoConfig") || Algorithms.Keys.Any(type.Is);

    /// <summary>The algorithm name passed as the first argument, when it is a constant.</summary>
    private static string? ConstantName(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct) =>
        invocation.ArgumentList.Arguments.FirstOrDefault() is { } argument
        && model.GetConstantValue(argument.Expression, ct) is { HasValue: true, Value: string name }
            ? name
            : null;

    private static string? FromType(ITypeSymbol? type) =>
        TypeRef.From(type) is { } created ? Algorithms.FirstOrDefault(a => created.Is(a.Key)).Value : null;

    /// <summary><c>HashAlgorithmName.MD5</c> and <c>HashAlgorithmName.SHA1</c>, e.g. passed to a signer or key derivation.</summary>
    private static string? FromAlgorithmName(MemberAccessExpressionSyntax access, SemanticModel model, CancellationToken ct)
    {
        if (access.Name.Identifier.ValueText is not ("MD5" or "SHA1"))
        {
            return null;
        }

        var owner = model.GetSymbolInfo(access, ct).Symbol?.ContainingType is { } containing
            ? TypeRef.From(containing)
            : TypeRef.FromSyntax(access.Expression);
        return owner is { } t && t.Is(Crypto + "HashAlgorithmName")
            ? AlgorithmNames[access.Name.Identifier.ValueText]
            : null;
    }
}
