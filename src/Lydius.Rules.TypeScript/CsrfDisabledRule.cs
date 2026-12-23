using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>csrf: false</c>, and csurf's <c>ignoreMethods</c> with methods that change data.
/// </summary>
[LydiusRule(
    "typescript/csrf-disabled",
    FindingKind.Sast,
    "CSRF protection turned off",
    Severity.High,
    "csrf: false, and csurf's ignoreMethods with methods that change data.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4502",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class CsrfDisabledRule() : TypeScriptNodeRule("pair")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("key") is { } key && node.Field("value") is { } value && Calls.Name(key) switch
        {
            "csrf" or "csrfProtection" or "csrfPrevention" => value.Kind == "false",
            "ignoreMethods" => value.Kind == "array" && value.NamedChildren.Any(m => TsSyntaxTree.StringValue(m) is "POST" or "PUT" or "PATCH" or "DELETE"),
            "checkOrigin" => value.Kind == "false",
            _ => false,
        } ? At(node, "Other sites can send requests with the user's session. Leave this on.") : null;
}
