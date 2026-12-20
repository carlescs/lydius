using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Broken hash functions: <c>MessageDigest.getInstance</c> with MD2, MD4, MD5 or SHA-1 (a constant algorithm name),
/// Apache Commons Codec's <c>DigestUtils.md5*</c>/<c>sha1*</c>/<c>sha*</c> and Guava's <c>Hashing.md5()</c> and
/// <c>Hashing.sha1()</c>.
/// </summary>
[LydiusRule(
    "java/weak-hash",
    FindingKind.Sast,
    "Weak hash algorithm",
    Severity.Medium,
    "MD5, MD4, MD2 or SHA-1 used through MessageDigest, Commons Codec's DigestUtils or Guava's Hashing.",
    HelpUri = "https://cwe.mitre.org/data/definitions/327.html",
    Group = "Cryptography",
    IsSecurityHotspot = true)]
public sealed class WeakHashRule : IJavaRule
{
    private static readonly HashSet<string> WeakAlgorithms = new(StringComparer.OrdinalIgnoreCase)
    {
        "md2", "md4", "md5", "sha1", "sha-1", "sha",
    };

    private static readonly HashSet<string> DigestUtilsMethods = new(StringComparer.Ordinal)
    {
        "md2", "md2Hex", "md5", "md5Hex", "sha", "shaHex", "sha1", "sha1Hex", "getMd2Digest", "getMd5Digest", "getShaDigest", "getSha1Digest",
    };

    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("method_invocation"))
        {
            if (Algorithm(tree, call) is not (var function, var algorithm))
            {
                continue;
            }

            yield return new JavaRuleMatch(
                call,
                $"{function} uses {algorithm}, which is broken: collisions can be computed (CWE-327). Use SHA-256 or stronger, and a password hash (Argon2, bcrypt, scrypt, PBKDF2) for passwords.");
        }
    }

    private static (string Function, string Algorithm)? Algorithm(JavaSyntaxTree tree, JavaNode call)
    {
        var method = JavaSyntaxTree.MethodName(call);
        var receiver = JavaSyntaxTree.Receiver(call);
        if (method == "getInstance" && tree.IsType(receiver, "java.security.MessageDigest")
            && JavaSyntaxTree.Arguments(call) is [var first, ..] && JavaSyntaxTree.StringValue(first) is { } name && WeakAlgorithms.Contains(name))
        {
            return ("MessageDigest.getInstance", name.ToUpperInvariant());
        }

        if (method is not null && DigestUtilsMethods.Contains(method)
            && (tree.IsType(receiver, "org.apache.commons.codec.digest.DigestUtils")
                || receiver is null && tree.StaticImport(method) == $"org.apache.commons.codec.digest.DigestUtils.{method}"))
        {
            return ($"DigestUtils.{method}", DigestUtilsAlgorithm(method));
        }

        if (method is "md5" or "sha1" && JavaSyntaxTree.Arguments(call).Count == 0 && tree.IsType(receiver, "com.google.common.hash.Hashing"))
        {
            return ($"Hashing.{method}", method == "md5" ? "MD5" : "SHA-1");
        }

        return null;
    }

    private static string DigestUtilsAlgorithm(string method) => method.ToLowerInvariant() switch
    {
        var m when m.Contains("md5", StringComparison.Ordinal) => "MD5",
        var m when m.Contains("md2", StringComparison.Ordinal) => "MD2",
        _ => "SHA-1",
    };
}
