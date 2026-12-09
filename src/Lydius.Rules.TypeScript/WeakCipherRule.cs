using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Broken or misused ciphers in Node's <c>crypto</c> (CWE-327): DES, RC2, RC4 and Blowfish (High), Triple DES and the
/// ECB mode, which encrypts equal blocks to equal ciphertext (Medium), with <c>createCipheriv</c> and
/// <c>createDecipheriv</c>; and the removed <c>createCipher</c>/<c>createDecipher</c>, which derive the key with one
/// round of MD5 and use no IV (High). The algorithm must be a string the rule can read.
/// </summary>
[LydiusRule(
    "typescript/weak-cipher",
    FindingKind.Sast,
    "Weak cipher",
    Severity.High,
    "crypto.createCipheriv with DES, RC2, RC4 or Blowfish, Triple DES or ECB (Medium), and crypto.createCipher.",
    HelpUri = "https://cwe.mitre.org/data/definitions/327.html",
    Group = "Cryptography")]
public sealed class WeakCipherRule : ITypeScriptRule
{
    private static readonly HashSet<string> CryptoModules = new(StringComparer.Ordinal) { "crypto", "node:crypto" };

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("call_expression"))
        {
            ct.ThrowIfCancellationRequested();
            if (call.Field("function") is not { } callee || tree.Resolve(callee) is not { } target || !CryptoModules.Contains(target.Module))
            {
                continue;
            }

            if (target.Name is "createCipher" or "createDecipher")
            {
                yield return new TsRuleMatch(call, $"crypto.{target.Name} derives the key from the password with a single MD5 and uses no IV, so equal messages encrypt alike and keys are easy to guess (CWE-327). Use createCipheriv with aes-256-gcm, a key from scrypt and a random IV.");
                continue;
            }

            if (target.Name is not ("createCipheriv" or "createDecipheriv") || StringFlow.Arguments(call) is not [var first, ..]
                || Algorithm(first) is not { } algorithm || Weakness(algorithm) is not var (problem, severity))
            {
                continue;
            }

            yield return new TsRuleMatch(call, $"{algorithm} {problem} (CWE-327). Use aes-256-gcm (or chacha20-poly1305) with a random IV.", severity);
        }
    }

    private static string? Algorithm(TsNode argument)
    {
        argument = TsSyntaxTree.Unwrap(argument);
        if (argument.Kind == "identifier" && StringFlow.Values(argument) is [var only])
        {
            argument = only;
        }

        return TsSyntaxTree.StringValue(argument)?.ToLowerInvariant();
    }

    private static (string Problem, Severity Severity)? Weakness(string algorithm)
    {
        if (algorithm.StartsWith("des-ede", StringComparison.Ordinal) || algorithm is "des3")
        {
            return ("is Triple DES, deprecated and limited to 64-bit blocks (Sweet32)", Severity.Medium);
        }

        if (algorithm.StartsWith("des", StringComparison.Ordinal) || algorithm.StartsWith("rc2", StringComparison.Ordinal)
            || algorithm.StartsWith("rc4", StringComparison.Ordinal) || algorithm.StartsWith("bf", StringComparison.Ordinal)
            || algorithm.StartsWith("blowfish", StringComparison.Ordinal))
        {
            return ("is a broken cipher whose keys or output can be recovered", Severity.High);
        }

        return algorithm.EndsWith("-ecb", StringComparison.Ordinal)
            ? ("uses ECB mode, which encrypts equal blocks to equal ciphertext and shows the data's patterns", Severity.Medium)
            : null;
    }
}
