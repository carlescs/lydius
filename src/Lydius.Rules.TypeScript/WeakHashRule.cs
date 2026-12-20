using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Broken hash functions: <c>createHash</c> and <c>createHmac</c> of Node's <c>crypto</c> with MD5, MD4, MD2 or SHA-1,
/// and Web Crypto's <c>crypto.subtle.digest('SHA-1', …)</c>. The algorithm must be a constant.
/// </summary>
[LydiusRule(
    "typescript/weak-hash",
    FindingKind.Sast,
    "Weak hash algorithm",
    Severity.Medium,
    "MD5, MD4 or SHA-1 used through crypto.createHash, createHmac or crypto.subtle.digest.",
    HelpUri = "https://cwe.mitre.org/data/definitions/327.html",
    Group = "Cryptography",
    IsSecurityHotspot = true)]
public sealed class WeakHashRule : ITypeScriptRule
{
    private static readonly HashSet<string> WeakAlgorithms = new(StringComparer.OrdinalIgnoreCase)
    {
        "md2", "md4", "md5", "sha1", "sha-1", "rsa-md5", "rsa-sha1", "md5-sha1",
    };

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("call_expression"))
        {
            if (Function(tree, call) is { } function && StringFlow.Arguments(call) is [var first, ..]
                && TsSyntaxTree.StringValue(first) is { } algorithm && WeakAlgorithms.Contains(algorithm))
            {
                yield return new TsRuleMatch(
                    call,
                    $"{function} uses {algorithm.ToUpperInvariant()}, which is broken: collisions can be computed (CWE-327). Use SHA-256 or stronger, and a password hash (scrypt, argon2, bcrypt) for passwords.");
            }
        }
    }

    private static string? Function(TsSyntaxTree tree, TsNode call)
    {
        if (call.Field("function") is not { } callee)
        {
            return null;
        }

        if (tree.Resolve(callee) is { Module: "crypto", Name: "createHash" or "createHmac" } target)
        {
            return $"crypto.{target.Name}";
        }

        // The global crypto (Node 19+, browsers): crypto.createHash and crypto.subtle.digest.
        return TsSyntaxTree.Unwrap(callee).Text switch
        {
            "crypto.createHash" or "crypto.createHmac" => TsSyntaxTree.Unwrap(callee).Text,
            "crypto.subtle.digest" or "window.crypto.subtle.digest" or "globalThis.crypto.subtle.digest" or "subtle.digest" => "crypto.subtle.digest",
            _ => null,
        };
    }
}
