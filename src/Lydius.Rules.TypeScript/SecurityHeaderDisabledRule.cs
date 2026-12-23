using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Helmet options that turn off the content security policy, MIME sniffing protection, the referrer policy or strict
/// transport security.
/// </summary>
[LydiusRule(
    "typescript/security-header-disabled",
    FindingKind.Sast,
    "Security header turned off",
    Severity.Medium,
    "Helmet options that turn off the content security policy, MIME sniffing protection, the referrer policy or strict transport security.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5728",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class SecurityHeaderDisabledRule() : TypeScriptNodeRule("pair")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("key") is { } key && Calls.Name(key) is ("contentSecurityPolicy" or "noSniff" or "xContentTypeOptions" or "referrerPolicy" or "hsts" or "strictTransportSecurity" or "frameguard" or "xFrameOptions") and var name && node.Field("value") is { } value
            && node.Parent is { Kind: "object", Parent: { Kind: "arguments", Parent: { } call } } && Ts.Callee(call) is "helmet" or "helmet.default"
            && (value.Kind == "false" || Ts.Option(value, "policy") is { } policy && TsSyntaxTree.StringValue(policy) is "unsafe-url" or "no-referrer-when-downgrade" || Ts.Option(value, "maxAge") is { Kind: "number" } age && int.TryParse(age.Text, out var seconds) && seconds < 15552000)
            ? At(node, $"{name} protects visitors. Leave it on, and adjust it instead.")
            : null;
}
