using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>setEnabledForExtensions(true)</c> of Apache XML-RPC: requests can carry serialized Java objects.
/// </summary>
[LydiusRule(
    "java/xmlrpc-extensions",
    FindingKind.Sast,
    "XML-RPC extensions turned on",
    Severity.High,
    "setEnabledForExtensions(true) of Apache XML-RPC: requests can carry serialized Java objects.",
    HelpUri = "https://cwe.mitre.org/data/definitions/502.html",
    Group = "Deserialization")]
public sealed class XmlrpcExtensionsRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "setEnabledForExtensions" && J.Arg(node, 0)?.Kind == "true" ? At(node, "Requests can carry serialized objects, which can run code (CWE-502). Leave it off.") : null;
}
