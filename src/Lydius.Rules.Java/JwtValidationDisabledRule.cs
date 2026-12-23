using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Algorithm.none()</c> of java-jwt, and jjwt's <c>parse(…)</c> on a parser with a key, which accepts unsigned
/// tokens.
/// </summary>
[LydiusRule(
    "java/jwt-validation-disabled",
    FindingKind.Sast,
    "JWT without a signature",
    Severity.High,
    "Algorithm.none() of java-jwt, and jjwt's parse(…) on a parser with a key, which accepts unsigned tokens.",
    HelpUri = "https://cwe.mitre.org/data/definitions/347.html",
    Group = "Authentication")]
public sealed class JwtValidationDisabledRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "none" && J.Args(node).Count == 0 && J.Receiver(node)?.Text.EndsWith("Algorithm", StringComparison.Ordinal) == true || J.Name(node) == "parse" && J.Args(node).Count == 1 && J.Chain(node).Any(c => J.Name(c) is "setSigningKey" or "verifyWith") && J.Chain(node).Last() is { } first && J.Receiver(first)?.Text.EndsWith("Jwts", StringComparison.Ordinal) == true ? At(node, "Anyone can write such a token (CWE-347). Verify the signature: parseSignedClaims, or an HMAC or RSA algorithm.") : null;
}
