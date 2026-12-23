using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>SearchControls</c> with <c>returningObjFlag</c> true: the directory decides which classes are loaded.
/// </summary>
[LydiusRule(
    "java/ldap-object-deserialization",
    FindingKind.Sast,
    "Java objects read from LDAP",
    Severity.High,
    "SearchControls with returningObjFlag true: the directory decides which classes are loaded.",
    HelpUri = "https://cwe.mitre.org/data/definitions/502.html",
    Group = "Deserialization")]
public sealed class LdapObjectDeserializationRule() : JavaNodeRule("object_creation_expression", "method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsNew(node, "javax.naming.directory.SearchControls") && J.Arg(node, 4)?.Kind == "true" || J.Name(node) == "setReturningObjFlag" && J.Arg(node, 0)?.Kind == "true" ? At(node, "Whoever can write to the directory can run code here (CWE-502). Pass false.") : null;
}
