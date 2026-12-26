using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// CBC, CTR, CFB, OFB and GCM with an IV or nonce that is constant, empty or never filled.
/// </summary>
[LydiusRule(
    "go/predictable-iv",
    FindingKind.Sast,
    "Predictable IV or nonce",
    Severity.High,
    "CBC, CTR, CFB, OFB and GCM with an IV or nonce that is constant, empty or never filled.",
    HelpUri = "https://cwe.mitre.org/data/definitions/329.html",
    Group = "Cryptography")]
public sealed class PredictableIvRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        var iv = G.Called(node) switch
        {
            "crypto/cipher.NewCBCEncrypter" or "crypto/cipher.NewCTR" or "crypto/cipher.NewCFBEncrypter" or "crypto/cipher.NewOFB" => G.Arg(node, 1),
            null when G.Name(node) == "Seal" && G.Args(node).Count == 4 && node.Tree.Imports.Values.Contains("crypto/cipher") => G.Arg(node, 1),
            _ => null,
        };
        return Bytes.IsConstant(iv) || Bytes.IsNeverFilled(iv) || IsKey(node, iv)
            ? At(node, "Equal texts give equal results, and with CTR and GCM the key can leak (CWE-329). Fill the IV with crypto/rand for each message.") : null;
    }

    /// <summary><c>key[:aes.BlockSize]</c>, where <c>key</c> made the cipher.</summary>
    private static bool IsKey(GoNode call, GoNode? iv) => iv is { Kind: "slice_expression" } && iv.Field("operand") is { Kind: "identifier" } name && G.Declaration(call) is { } function
        && function.Descendants("call_expression").Any(c => G.Calls(c, "crypto/aes.NewCipher") && G.Arg(c, 0)?.Text == name.Text);
}
