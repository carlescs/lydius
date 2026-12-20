using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Initialization vectors fixed in the source (CWE-329): <c>aes.IV = new byte[] { … }</c>,
/// <c>CreateEncryptor(key, Encoding.UTF8.GetBytes("…"))</c> and <c>EncryptCbc(data, constantIv)</c>. With the same IV
/// and key, equal plaintexts encrypt to equal ciphertexts, and CBC leaks which messages share a prefix. Generate a new
/// IV for each message (<c>aes.GenerateIV()</c> or <c>RandomNumberGenerator.GetBytes</c>) and send it with the
/// ciphertext. Decryption, which must reuse the sender's IV, is not reported.
/// </summary>
[LydiusRule(
    "csharp/predictable-iv",
    FindingKind.Sast,
    "Predictable IV",
    Severity.High,
    "Initialization vectors fixed in the source, set on a cipher or passed to CreateEncryptor or EncryptCbc.",
    HelpUri = "https://cwe.mitre.org/data/definitions/329.html",
    Group = "Cryptography")]
public sealed class PredictableIvRule : ICSharpRule
{
    private const string Message =
        "This IV is fixed in the source, so equal messages encrypt to equal ciphertexts and patterns leak (CWE-329). Generate a random IV for each message (GenerateIV or RandomNumberGenerator.GetBytes) and send it along with the ciphertext.";

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            switch (node)
            {
                case AssignmentExpressionSyntax assignment when MemberAssignment.Of(assignment, model, ct) is { Name: "IV" } member
                    && member.IsOn("System.Security.Cryptography.SymmetricAlgorithm") && ConstantBytes.Is(assignment.Right, model, ct):
                    yield return new RuleMatch(assignment, Message);
                    break;

                case InvocationExpressionSyntax invocation when Expressions.NameOf(invocation.Expression) is "CreateEncryptor" or "EncryptCbc" or "EncryptCfb"
                    && CallTarget.Of(invocation, model, ct) is { } call
                    && (call.ContainingType?.Is("System.Security.Cryptography.SymmetricAlgorithm") == true || call.ReceiverTypes.Any(t => t.Is("System.Security.Cryptography.SymmetricAlgorithm")))
                    && call.Argument(invocation.ArgumentList, call.Name == "CreateEncryptor" ? "rgbIV" : "iv", 1) is { } iv
                    && ConstantBytes.Is(iv.Expression, model, ct):
                    yield return new RuleMatch(iv, Message);
                    break;
            }
        }
    }
}
