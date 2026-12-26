using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// RSA keys under 2048 bits, and DSA keys of 1024 bits.
/// </summary>
[LydiusRule(
    "go/weak-crypto-key",
    FindingKind.Sast,
    "Short cryptographic key",
    Severity.High,
    "RSA keys under 2048 bits, and DSA keys of 1024 bits.",
    HelpUri = "https://cwe.mitre.org/data/definitions/326.html",
    Group = "Cryptography")]
public sealed class WeakCryptoKeyRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (G.Calls(node, "crypto/rsa.GenerateKey", "crypto/rsa.GenerateMultiPrimeKey") && G.Integer(G.Arg(node, G.Args(node).Count - 1)) is < 2048 and var bits)
        {
            return At(node, $"{bits} bits is too short for RSA (CWE-326). Use at least 2048, better 3072.");
        }

        return G.Calls(node, "crypto/dsa.GenerateParameters") && G.Arg(node, 2) is { } size && node.Tree.Resolve(size) == "crypto/dsa.L1024N160"
            ? At(node, "1024 bits is too short for DSA (CWE-326). Use crypto/ed25519.") : null;
    }
}
