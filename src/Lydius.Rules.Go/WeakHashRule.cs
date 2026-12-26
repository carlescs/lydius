using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// MD4, MD5, SHA-1 and RIPEMD-160.
/// </summary>
[LydiusRule(
    "go/weak-hash",
    FindingKind.Sast,
    "Weak hash",
    Severity.Medium,
    "MD4, MD5, SHA-1 and RIPEMD-160.",
    HelpUri = "https://cwe.mitre.org/data/definitions/327.html",
    Group = "Cryptography",
    IsSecurityHotspot = true)]
public sealed class WeakHashRule() : GoNodeRule("call_expression", "selector_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Kind == "selector_expression")
        {
            // hmac.New(md5.New, key) names the function without calling it.
            return node.Parent is { Kind: "argument_list" } && node.Tree.Resolve(node) is { } function && Hashes.TryGetValue(function, out var passed) ? At(node, Message(passed)) : null;
        }

        return G.Called(node) is { } called && Hashes.TryGetValue(called, out var name) ? At(node, Message(name)) : null;
    }

    private static readonly Dictionary<string, string> Hashes = new(StringComparer.Ordinal)
    {
        ["crypto/md5.New"] = "MD5",
        ["crypto/md5.Sum"] = "MD5",
        ["crypto/sha1.New"] = "SHA-1",
        ["crypto/sha1.Sum"] = "SHA-1",
        ["golang.org/x/crypto/md4.New"] = "MD4",
        ["golang.org/x/crypto/ripemd160.New"] = "RIPEMD-160",
    };

    private static string Message(string name) => $"Others can make a second text with the same {name} (CWE-327). Use SHA-256, unless this is only a checksum.";
}
