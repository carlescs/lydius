using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// tls.Config with InsecureSkipVerify, and SSH clients that accept any host key.
/// </summary>
[LydiusRule(
    "go/tls-validation-disabled",
    FindingKind.Sast,
    "TLS validation disabled",
    Severity.High,
    "tls.Config with InsecureSkipVerify, and SSH clients that accept any host key.",
    HelpUri = "https://cwe.mitre.org/data/definitions/295.html",
    Group = "Cryptography")]
public sealed class TlsValidationDisabledRule() : GoNodeRule("composite_literal", "assignment_statement", "call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Kind == "call_expression")
        {
            return G.Calls(node, "golang.org/x/crypto/ssh.InsecureIgnoreHostKey") ? At(node, "Any server can answer as this one (CWE-295). Use ssh.FixedHostKey or the knownhosts package.") : null;
        }

        if (G.AssignedField(node, "crypto/tls.Config", "InsecureSkipVerify", isUnique: true) is not { Kind: "true" } value || ChecksItself(node))
        {
            return null;
        }

        var place = value.Parent is { Kind: "literal_element" } element ? element.Parent! : node;
        return At(place, "Anyone between the two ends can read and change the traffic (CWE-295). Remove InsecureSkipVerify, and add the certificate to RootCAs if it is your own.");
    }

    /// <summary><c>VerifyConnection</c> or <c>VerifyPeerCertificate</c> replace the check that is turned off.</summary>
    private static bool ChecksItself(GoNode node) => node.Kind == "composite_literal"
        ? G.FieldValue(node, "VerifyConnection") is not null || G.FieldValue(node, "VerifyPeerCertificate") is not null
        : G.Function(node) is { } function && function.Descendants("field_identifier").Any(f => f.Text is "VerifyConnection" or "VerifyPeerCertificate");
}
