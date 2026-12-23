using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Context.SECURITY_AUTHENTICATION</c> set to <c>"none"</c>.
/// </summary>
[LydiusRule(
    "java/unauthenticated-ldap",
    FindingKind.Sast,
    "LDAP connection without a password",
    Severity.High,
    "Context.SECURITY_AUTHENTICATION set to \"none\".",
    HelpUri = "https://cwe.mitre.org/data/definitions/521.html",
    Group = "Authentication")]
public sealed class UnauthenticatedLdapRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "put" or "setProperty" or "addToEnvironment" && J.Args(node) is [{ } key, { } value] && (key.Text.EndsWith("SECURITY_AUTHENTICATION", StringComparison.Ordinal) || J.Text(key) == "java.naming.security.authentication") && J.Text(value) == "none" ? At(node, "Anyone can connect (CWE-521). Use \"simple\" over TLS, or \"DIGEST-MD5\".") : null;
}
