using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// DOMPurify options that let scripts through: <c>ADD_TAGS: ['script']</c>, event handlers in <c>ADD_ATTR</c>,
/// <c>ALLOW_UNKNOWN_PROTOCOLS</c>, <c>SAFE_FOR_XML: false</c>.
/// </summary>
[LydiusRule(
    "typescript/sanitizer-bypass",
    FindingKind.Sast,
    "DOMPurify told to keep scripts",
    Severity.High,
    "DOMPurify options that let scripts through: ADD_TAGS: ['script'], event handlers in ADD_ATTR, ALLOW_UNKNOWN_PROTOCOLS, SAFE_FOR_XML: false.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8479",
    Group = "Injection",
    IsSecurityHotspot = true)]
public sealed class SanitizerBypassRule() : TypeScriptNodeRule("pair")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("key") is { } key && node.Field("value") is { } value && (Calls.Name(key) switch
        {
            "ADD_TAGS" or "ALLOWED_TAGS" => value.Kind == "array" && value.NamedChildren.Any(t => TsSyntaxTree.StringValue(t)?.ToUpperInvariant() is "SCRIPT" or "IFRAME" or "OBJECT" or "EMBED"),
            "ADD_ATTR" or "ALLOWED_ATTR" => value.Kind == "array" && value.NamedChildren.Any(t => TsSyntaxTree.StringValue(t) is { } name && name.StartsWith("on", StringComparison.OrdinalIgnoreCase) || TsSyntaxTree.StringValue(t) == "srcdoc"),
            "ALLOW_UNKNOWN_PROTOCOLS" => value.Kind == "true",
            "SAFE_FOR_XML" => value.Kind == "false",
            _ => false,
        }) ? At(node, "This lets scripts through the sanitizer. Leave it out.") : null;
}
