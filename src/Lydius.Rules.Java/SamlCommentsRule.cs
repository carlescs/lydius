using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>setIgnoreComments(false)</c> on OpenSAML parser pools: <c>admin&lt;!----&gt;@evil</c> can be read as
/// <c>admin</c>.
/// </summary>
[LydiusRule(
    "java/saml-comments",
    FindingKind.Sast,
    "SAML parser that drops comments",
    Severity.High,
    "setIgnoreComments(false) on OpenSAML parser pools: admin<!---->@evil can be read as admin.",
    HelpUri = "https://cwe.mitre.org/data/definitions/287.html",
    Group = "Authentication")]
public sealed class SamlCommentsRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "setIgnoreComments" && J.Arg(node, 0)?.Kind == "false" && J.Simple(J.TypeOf(J.Receiver(node))) is "BasicParserPool" or "StaticBasicParserPool" ? At(node, "Text around a comment can be cut off, which lets users sign in as others (CWE-287). Remove this call.") : null;
}
