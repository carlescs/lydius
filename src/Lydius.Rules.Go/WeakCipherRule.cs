using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// DES, triple DES, RC4, Blowfish, CAST5, TEA and XTEA, AES block by block (ECB), and RSA with PKCS #1 v1.5 padding.
/// </summary>
[LydiusRule(
    "go/weak-cipher",
    FindingKind.Sast,
    "Weak cipher",
    Severity.High,
    "DES, triple DES, RC4, Blowfish, CAST5, TEA and XTEA, AES block by block (ECB), and RSA with PKCS #1 v1.5 padding.",
    HelpUri = "https://cwe.mitre.org/data/definitions/327.html",
    Group = "Cryptography")]
public sealed class WeakCipherRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (G.Called(node) is { } called)
        {
            if (Ciphers.TryGetValue(called, out var name))
            {
                return At(node, $"{name} can be broken (CWE-327). Use AES-GCM or ChaCha20-Poly1305.");
            }

            return called is "crypto/rsa.EncryptPKCS1v15" or "crypto/rsa.DecryptPKCS1v15" ? At(node, "This padding lets attackers decrypt messages by asking often (CWE-780). Use rsa.EncryptOAEP.") : null;
        }

        return G.Name(node) is "Encrypt" or "Decrypt" && G.Args(node).Count == 2 && G.Receiver(node) is { Kind: "identifier" } block && G.Values(block).Any(v => G.Calls(v, "crypto/aes.NewCipher")) && node.Ancestors().TakeWhile(a => !G.IsFunction(a)).Any(a => a.Kind == "for_statement")
            ? At(node, "Equal blocks give equal results, which shows patterns (ECB, CWE-327). Use cipher.NewGCM.") : null;
    }

    private static readonly Dictionary<string, string> Ciphers = new(StringComparer.Ordinal)
    {
        ["crypto/des.NewCipher"] = "DES",
        ["crypto/des.NewTripleDESCipher"] = "Triple DES",
        ["crypto/rc4.NewCipher"] = "RC4",
        ["golang.org/x/crypto/blowfish.NewCipher"] = "Blowfish",
        ["golang.org/x/crypto/blowfish.NewSaltedCipher"] = "Blowfish",
        ["golang.org/x/crypto/cast5.NewCipher"] = "CAST5",
        ["golang.org/x/crypto/tea.NewCipher"] = "TEA",
        ["golang.org/x/crypto/xtea.NewCipher"] = "XTEA",
    };
}
