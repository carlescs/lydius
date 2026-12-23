using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes that extend <c>MessageDigest</c> or <c>CipherSpi</c>.
/// </summary>
[LydiusRule(
    "java/custom-crypto",
    FindingKind.Sast,
    "Home-made cryptography",
    Severity.Medium,
    "Classes that extend MessageDigest or CipherSpi.",
    HelpUri = "https://cwe.mitre.org/data/definitions/327.html",
    Group = "Cryptography",
    IsSecurityHotspot = true)]
public sealed class CustomCryptoRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Superclass(node) is { } parent && node.Tree.IsAnyType(parent, "java.security.MessageDigest", "java.security.MessageDigestSpi", "javax.crypto.CipherSpi", "javax.crypto.MacSpi") ? At(node.Field("name")!, "Algorithms of one's own are easily broken (CWE-327). Use one of the standard ones.") : null;
}
