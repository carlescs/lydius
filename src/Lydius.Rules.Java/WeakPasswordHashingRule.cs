using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>PBEKeySpec</c> with constant salt or under 100,000 iterations, and Spring's <c>NoOpPasswordEncoder</c>,
/// <c>StandardPasswordEncoder</c>, <c>MessageDigestPasswordEncoder</c>, <c>Md4PasswordEncoder</c> and
/// <c>LdapShaPasswordEncoder</c>.
/// </summary>
[LydiusRule(
    "java/weak-password-hashing",
    FindingKind.Sast,
    "Password hashed too fast or with a fixed salt",
    Severity.High,
    "PBEKeySpec with constant salt or under 100,000 iterations, and Spring's NoOpPasswordEncoder, StandardPasswordEncoder, MessageDigestPasswordEncoder, Md4PasswordEncoder and LdapShaPasswordEncoder.",
    HelpUri = "https://cwe.mitre.org/data/definitions/916.html",
    Group = "Cryptography")]
public sealed class WeakPasswordHashingRule() : JavaNodeRule("object_creation_expression", "method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Name(node) == "getInstance" && J.Receiver(node)?.Text == "NoOpPasswordEncoder" || node.Kind == "object_creation_expression" && J.Simple(node.Field("type")) is "StandardPasswordEncoder" or "MessageDigestPasswordEncoder" or "Md4PasswordEncoder" or "LdapShaPasswordEncoder")
        {
            return At(node, "This keeps passwords as text or with a fast hash, so stolen ones are read quickly (CWE-916). Use BCryptPasswordEncoder or Argon2PasswordEncoder.");
        }

        if (!J.IsNew(node, "javax.crypto.spec.PBEKeySpec", "javax.crypto.spec.PBEParameterSpec"))
        {
            return null;
        }

        var offset = J.Simple(node.Field("type")) == "PBEKeySpec" ? 1 : 0;
        if (J.Arg(node, offset) is { } salt && Bytes.IsConstant(salt))
        {
            return At(node, "All passwords get the same salt, so one table cracks them all (CWE-760). Use 16 random bytes for each.");
        }

        if (J.Arg(node, offset + 1) is { } count && (J.Integer(count) ?? J.Integer(J.VariableOf(count) is { } variable && J.Has(variable.Declaration, "final") ? variable.Value : null)) is < 100_000 and var iterations)
        {
            return At(count, $"{iterations} iterations make guessing cheap (CWE-916). Use at least 100,000; OWASP suggests 600,000 with SHA-256.");
        }

        return null;
    }
}
