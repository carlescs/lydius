using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Broken or legacy symmetric ciphers and the ECB mode: <c>DES.Create()</c>, <c>new RC2CryptoServiceProvider()</c>,
/// <c>SymmetricAlgorithm.Create("DES")</c>, <c>TripleDES.Create()</c> (Medium), <c>CipherMode.ECB</c> and
/// <c>EncryptEcb</c>/<c>DecryptEcb</c> (Medium).
/// </summary>
[LydiusRule(
    "csharp/weak-cipher",
    FindingKind.Sast,
    "Weak cipher",
    Severity.High,
    "DES and RC2, Triple DES (Medium) and the ECB mode (Medium).",
    HelpUri = "https://cwe.mitre.org/data/definitions/327.html",
    Group = "Cryptography")]
public sealed class WeakCipherRule : ICSharpRule
{
    private const string Crypto = "System.Security.Cryptography.";

    private static readonly Dictionary<string, string> Algorithms = new(StringComparer.Ordinal)
    {
        [Crypto + "DES"] = "DES",
        [Crypto + "DESCryptoServiceProvider"] = "DES",
        [Crypto + "RC2"] = "RC2",
        [Crypto + "RC2CryptoServiceProvider"] = "RC2",
        [Crypto + "TripleDES"] = "Triple DES",
        [Crypto + "TripleDESCryptoServiceProvider"] = "Triple DES",
        [Crypto + "TripleDESCng"] = "Triple DES",
    };

    private static readonly Dictionary<string, string> AlgorithmNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DES"] = "DES",
        ["System.Security.Cryptography.DES"] = "DES",
        ["RC2"] = "RC2",
        ["System.Security.Cryptography.RC2"] = "RC2",
        ["3DES"] = "Triple DES",
        ["TripleDES"] = "Triple DES",
        ["Triple DES"] = "Triple DES",
        ["System.Security.Cryptography.TripleDES"] = "Triple DES",
    };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            switch (node)
            {
                case InvocationExpressionSyntax invocation when FromCall(invocation, model, ct) is { } found:
                    yield return found == "ECB" ? Ecb(node) : Cipher(node, found);
                    break;

                case BaseObjectCreationExpressionSyntax creation
                    when TypeRef.From(model.GetTypeInfo(creation, ct).Type) is { } created
                    && Algorithms.FirstOrDefault(a => created.Is(a.Key)).Value is { } algorithm:
                    yield return Cipher(node, algorithm);
                    break;

                case MemberAccessExpressionSyntax access
                    when access.Parent is not InvocationExpressionSyntax
                    && MemberAssignment.IsEnumMember(access, Crypto + "CipherMode", "ECB", model, ct):
                    yield return Ecb(node);
                    break;
            }
        }
    }

    private static RuleMatch Cipher(SyntaxNode node, string algorithm) => new(
        node,
        algorithm == "Triple DES"
            ? "Triple DES is a legacy cipher with a 64-bit block, deprecated for new data (CWE-327). Use AES-GCM or ChaCha20-Poly1305."
            : $"{algorithm} is a broken cipher: its key or block is small enough to break (CWE-327). Use AES-GCM or ChaCha20-Poly1305.",
        algorithm == "Triple DES" ? Severity.Medium : null);

    private static RuleMatch Ecb(SyntaxNode node) => new(
        node,
        "ECB mode encrypts equal blocks to equal ciphertext, so patterns in the data show through (CWE-327). Use an authenticated mode such as AES-GCM.",
        Severity.Medium);

    private static string? FromCall(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (CallTarget.Of(invocation, model, ct) is not { } call)
        {
            return null;
        }

        // aes.EncryptEcb(…), aes.DecryptEcb(…)
        if (IsEcbCall(call))
        {
            return "ECB";
        }

        if (call.ContainingType is not { } type || call.Name is not ("Create" or "CreateFromName"))
        {
            return null;
        }

        // DES.Create(), TripleDES.Create()
        if (call.Name == "Create" && invocation.ArgumentList.Arguments.Count == 0)
        {
            return Algorithms.FirstOrDefault(a => type.Is(a.Key)).Value;
        }

        // SymmetricAlgorithm.Create("DES"), CryptoConfig.CreateFromName("RC2")
        return IsFactory(type) && ConstantName(invocation, model, ct) is { } name ? AlgorithmNames.GetValueOrDefault(name) : null;
    }

    /// <summary><c>aes.EncryptEcb(…)</c>, <c>aes.DecryptEcb(…)</c> and their <c>Try</c> forms.</summary>
    private static bool IsEcbCall(CallTarget call) =>
        call.Name is "EncryptEcb" or "DecryptEcb" or "TryEncryptEcb" or "TryDecryptEcb"
        && (call.ContainingType is { } owner && owner.Is(Crypto + "SymmetricAlgorithm") || call.ReceiverTypes.Any(t => t.Is(Crypto + "SymmetricAlgorithm")));

    private static bool IsFactory(TypeRef type) =>
        type.Is(Crypto + "SymmetricAlgorithm") || type.Is(Crypto + "CryptoConfig") || Algorithms.Keys.Any(type.Is);

    /// <summary>The algorithm name passed as the first argument, when it is a constant.</summary>
    private static string? ConstantName(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct) =>
        invocation.ArgumentList.Arguments.FirstOrDefault() is { } argument
        && model.GetConstantValue(argument.Expression, ct) is { HasValue: true, Value: string name }
            ? name
            : null;
}
