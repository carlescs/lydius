using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>ActiveMQConnectionFactory.setTrustAllPackages(true)</c>: messages can create any object.
/// </summary>
[LydiusRule(
    "java/unsafe-activemq",
    FindingKind.Sast,
    "ActiveMQ trusts all packages",
    Severity.High,
    "ActiveMQConnectionFactory.setTrustAllPackages(true): messages can create any object.",
    HelpUri = "https://cwe.mitre.org/data/definitions/502.html",
    Group = "Deserialization")]
public sealed class UnsafeActivemqRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "setTrustAllPackages" && J.Arg(node, 0)?.Kind == "true" ? At(node, "Messages can create any object, which can run code (CWE-502). Use setTrustedPackages.") : null;
}
