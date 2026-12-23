using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// RSA, DSA and Diffie-Hellman keys under 2048 bits, and elliptic curves under 224.
/// </summary>
[LydiusRule(
    "typescript/short-key",
    FindingKind.Sast,
    "Key too short",
    Severity.High,
    "RSA, DSA and Diffie-Hellman keys under 2048 bits, and elliptic curves under 224.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4426",
    Group = "Cryptography")]
public sealed class ShortKeyRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Calls.CalleeName(node) switch
        {
            "generateKeyPair" or "generateKeyPairSync" when Ts.Args(node) is [_, var options, ..] => WeakOption(options),
            "createDiffieHellman" when Ts.Args(node) is [{ Kind: "number" } bits, ..] && IsShort(bits) => bits,
            "getDiffieHellman" when Ts.Args(node) is [var group, ..] && TsSyntaxTree.StringValue(group) is "modp1" or "modp2" or "modp5" => group,
            "createECDH" when Ts.Args(node) is [var curve, ..] && IsWeak(curve) => curve,
            _ => null,
        } is { } value)
        {
            return At(value, "Keys this short can be broken. Use at least 2048 bits for RSA, or a curve such as prime256v1.");
        }

        return null;
    }

    private static bool IsShort(TsNode node) => node.Kind == "number" && int.TryParse(node.Text, out var bits) && bits < 2048;

    private static bool IsWeak(TsNode node) => TsSyntaxTree.StringValue(node) is { } name && (name.Contains("112", StringComparison.Ordinal) || name.Contains("128", StringComparison.Ordinal) || name.Contains("160", StringComparison.Ordinal) || name.Contains("163", StringComparison.Ordinal) || name.Contains("192", StringComparison.Ordinal));

    private static TsNode? WeakOption(TsNode options)
    {
        if ((Ts.Option(options, "modulusLength") ?? Ts.Option(options, "primeLength")) is { } bits && IsShort(bits))
        {
            return bits;
        }

        return Ts.Option(options, "namedCurve") is { } curve && IsWeak(curve) ? curve : null;
    }
}
