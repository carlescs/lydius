using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>minVersion</c>, <c>maxVersion</c> or <c>secureProtocol</c> set to SSL 3, TLS 1.0 or TLS 1.1.
/// </summary>
[LydiusRule(
    "typescript/weak-tls-version",
    FindingKind.Sast,
    "Old TLS version allowed",
    Severity.High,
    "minVersion, maxVersion or secureProtocol set to SSL 3, TLS 1.0 or TLS 1.1.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4423",
    Group = "Cryptography")]
public sealed class WeakTlsVersionRule() : TypeScriptNodeRule("pair")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("key") is { } key && Calls.Name(key) is "minVersion" or "maxVersion" or "secureProtocol" && node.Field("value") is { } value && TsSyntaxTree.StringValue(value) is "TLSv1" or "TLSv1.1" or "SSLv3" or "TLSv1_method" or "TLSv1_1_method" or "SSLv3_method" or "SSLv2_method" or "TLSv1_client_method" or "TLSv1_server_method" or "TLSv1_1_client_method" or "TLSv1_1_server_method"
            ? At(value, "This version is broken. Ask for TLSv1.2 or TLSv1.3.")
            : null;
}
