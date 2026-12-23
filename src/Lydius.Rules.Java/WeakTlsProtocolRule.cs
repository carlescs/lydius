using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>SSLContext.getInstance("SSL")</c>, <c>"SSLv3"</c>, <c>"TLSv1"</c> and <c>"TLSv1.1"</c>,
/// <c>setEnabledProtocols</c> with them, and OkHttp's <c>TLS_1_0</c>.
/// </summary>
[LydiusRule(
    "java/weak-tls-protocol",
    FindingKind.Sast,
    "Outdated TLS version",
    Severity.High,
    "SSLContext.getInstance(\"SSL\"), \"SSLv3\", \"TLSv1\" and \"TLSv1.1\", setEnabledProtocols with them, and OkHttp's TLS_1_0.",
    HelpUri = "https://cwe.mitre.org/data/definitions/327.html",
    Group = "Transport security")]
public sealed class WeakTlsProtocolRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if ((J.IsStaticCall(node, "javax.net.ssl.SSLContext", "getInstance") || J.Name(node) is "setEnabledProtocols" or "setProtocols") && node.Field("arguments")!.Descendants("string_literal").FirstOrDefault(t => J.Text(t) is "SSL" or "SSLv2" or "SSLv3" or "TLSv1" or "TLSv1.0" or "TLSv1.1") is { } old)
        {
            return At(old, "This version has known attacks (CWE-327). Use TLSv1.2 or TLSv1.3.");
        }

        return J.Name(node) == "tlsVersions" && J.Args(node).FirstOrDefault(a => a.Text.EndsWith("TLS_1_0", StringComparison.Ordinal) || a.Text.EndsWith("TLS_1_1", StringComparison.Ordinal) || a.Text.EndsWith("SSL_3_0", StringComparison.Ordinal)) is { } version ? At(version, "This version has known attacks (CWE-327). Use TLS_1_2 or TLS_1_3.") : null;
    }
}
