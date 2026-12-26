using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// tls.Config that allows SSL 3.0, TLS 1.0 or TLS 1.1.
/// </summary>
[LydiusRule(
    "go/weak-tls-protocol",
    FindingKind.Sast,
    "Old TLS version",
    Severity.High,
    "tls.Config that allows SSL 3.0, TLS 1.0 or TLS 1.1.",
    HelpUri = "https://cwe.mitre.org/data/definitions/327.html",
    Group = "Transport security")]
public sealed class WeakTlsProtocolRule() : GoNodeRule("composite_literal", "assignment_statement")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        (G.AssignedField(node, "crypto/tls.Config", "MinVersion") ?? G.AssignedField(node, "crypto/tls.Config", "MaxVersion")) is { } first && (Old(first) ?? Old(G.AssignedField(node, "crypto/tls.Config", "MaxVersion"))) is { } version
            ? At(version, "SSL 3.0, TLS 1.0 and TLS 1.1 can be broken (CWE-327). Set MinVersion to tls.VersionTLS12 or later.") : null;

    private static GoNode? Old(GoNode? version) => version is not null && version.Tree.Resolve(version) is "crypto/tls.VersionSSL30" or "crypto/tls.VersionTLS10" or "crypto/tls.VersionTLS11" ? version : null;
}
