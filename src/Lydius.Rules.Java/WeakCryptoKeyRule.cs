using System.Globalization;
using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// RSA, DSA and DH keys under 2048 bits, AES keys under 128 and curves under 224 bits.
/// </summary>
[LydiusRule(
    "java/weak-crypto-key",
    FindingKind.Sast,
    "Short cryptographic key",
    Severity.High,
    "RSA, DSA and DH keys under 2048 bits, AES keys under 128 and curves under 224 bits.",
    HelpUri = "https://cwe.mitre.org/data/definitions/326.html",
    Group = "Cryptography")]
public sealed class WeakCryptoKeyRule() : JavaNodeRule("method_invocation", "object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "object_creation_expression")
        {
            return J.IsNew(node, "java.security.spec.ECGenParameterSpec") && J.Text(J.Arg(node, 0)) is { } curve && Regex.Match(curve, @"^(?:secp|prime|sect|c2pnb|c2tnb)(\d{3})", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)) is { Success: true } match && int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) < 224
                ? At(node, $"{curve} is too short (CWE-326). Use secp256r1.") : null;
        }

        if (J.Name(node) is not ("initialize" or "init") || J.Integer(J.Arg(node, 0)) is not { } size || J.VariableOf(J.Receiver(node)) is not { Value: { } created } || J.Name(created) != "getInstance" || J.Text(J.Arg(created, 0)) is not { } algorithm)
        {
            return null;
        }

        var minimum = algorithm.ToUpperInvariant() switch { "RSA" or "DSA" or "DH" or "DIFFIEHELLMAN" => 2048, "AES" => 128, "EC" => 224, _ => 0 };
        return size < minimum ? At(node, $"{size} bits is too short for {algorithm} (CWE-326). Use at least {minimum}.") : null;
    }
}
