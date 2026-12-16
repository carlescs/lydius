using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Broken or weak ciphers in <c>Cipher.getInstance</c> (a constant transformation): DES, RC2, RC4 and Blowfish (High),
/// Triple DES and the ECB mode, which shows patterns of the plain text, Medium. <c>"AES"</c> alone is AES in ECB mode
/// with most providers, so it is reported as ECB.
/// </summary>
[LydiusRule(
    "java/weak-cipher",
    FindingKind.Sast,
    "Weak cipher",
    Severity.High,
    "DES, RC2, RC4, Blowfish, Triple DES and ECB mode (also plain \"AES\") in Cipher.getInstance.",
    HelpUri = "https://cwe.mitre.org/data/definitions/327.html",
    Group = "Cryptography")]
public sealed class WeakCipherRule : IJavaRule
{
    private static readonly HashSet<string> Broken = new(StringComparer.OrdinalIgnoreCase)
    {
        "DES", "RC2", "RC4", "ARCFOUR", "Blowfish",
    };

    private static readonly HashSet<string> TripleDes = new(StringComparer.OrdinalIgnoreCase) { "DESede", "TripleDES", "3DES" };

    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("method_invocation"))
        {
            if (JavaSyntaxTree.MethodName(call) != "getInstance" || !tree.IsType(JavaSyntaxTree.Receiver(call), "javax.crypto.Cipher")
                || JavaSyntaxTree.Arguments(call) is not [var first, ..] || JavaSyntaxTree.StringValue(first) is not { } transformation)
            {
                continue;
            }

            var parts = transformation.Split('/');
            var algorithm = parts[0].Trim();
            var mode = parts.Length > 1 ? parts[1].Trim() : null;
            if (Broken.Contains(algorithm))
            {
                yield return new JavaRuleMatch(
                    call,
                    $"Cipher.getInstance uses {algorithm}, which is broken: its key or keystream can be recovered (CWE-327). Use AES/GCM/NoPadding or ChaCha20-Poly1305.");
            }
            else if (TripleDes.Contains(algorithm))
            {
                yield return new JavaRuleMatch(
                    call,
                    $"Cipher.getInstance uses Triple DES ({algorithm}), which is deprecated: its 64-bit blocks repeat after a few gigabytes (CWE-327). Use AES/GCM/NoPadding.",
                    Severity.Medium);
            }
            else if (string.Equals(mode, "ECB", StringComparison.OrdinalIgnoreCase) || mode is null && string.Equals(algorithm, "AES", StringComparison.OrdinalIgnoreCase))
            {
                yield return new JavaRuleMatch(
                    call,
                    $"Cipher.getInstance(\"{transformation}\") encrypts in ECB mode{(mode is null ? " (the default when no mode is named)" : string.Empty)}, so equal blocks of plain text give equal blocks of cipher text (CWE-327). Use AES/GCM/NoPadding with a random IV.",
                    Severity.Medium);
            }
        }
    }
}
