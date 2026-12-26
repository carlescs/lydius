using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// JWTs signed with none, accepted without a signature, or read with ParseUnverified.
/// </summary>
[LydiusRule(
    "go/jwt-validation-disabled",
    FindingKind.Sast,
    "JWT that is not verified",
    Severity.High,
    "JWTs signed with none, accepted without a signature, or read with ParseUnverified.",
    HelpUri = "https://cwe.mitre.org/data/definitions/347.html",
    Group = "Authentication")]
public sealed class JwtValidationDisabledRule() : GoNodeRule("call_expression", "selector_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Kind == "selector_expression")
        {
            return node.Tree.Resolve(node) is { } name && Libraries.Any(l => name.StartsWith(l, StringComparison.Ordinal)) && node.Field("field")?.Text is "SigningMethodNone" or "UnsafeAllowNoneSignatureType"
                ? At(node, "Anyone can write such a token (CWE-347). Sign it with HS256, RS256 or EdDSA.") : null;
        }

        return G.Name(node) == "ParseUnverified" && node.Tree.Imports.Values.Any(i => Libraries.Any(l => i.StartsWith(l, StringComparison.Ordinal)))
            ? At(node, "The signature is not checked, so anyone can write such a token (CWE-347). Use jwt.Parse with a key.") : null;
    }

    private static readonly string[] Libraries = ["github.com/golang-jwt/jwt", "github.com/dgrijalva/jwt-go", "github.com/form3tech-oss/jwt-go"];
}
