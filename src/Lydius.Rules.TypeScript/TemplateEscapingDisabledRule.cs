using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>autoescape: false</c> (Nunjucks), <c>noEscape: true</c> (Handlebars), <c>escapeHTML: false</c> and identity
/// <c>escape</c> functions: values can add scripts to the page.
/// </summary>
[LydiusRule(
    "typescript/template-escaping-disabled",
    FindingKind.Sast,
    "Template engine without escaping",
    Severity.High,
    "autoescape: false (Nunjucks), noEscape: true (Handlebars), escapeHTML: false and identity escape functions: values can add scripts to the page.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5247",
    Group = "Injection",
    IsSecurityHotspot = true)]
public sealed class TemplateEscapingDisabledRule() : TypeScriptNodeRule("pair")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("key") is { } key && node.Field("value") is { } value && (Calls.Name(key), value.Kind) is ("autoescape" or "autoEscape" or "escapeHTML", "false") or ("noEscape", "true") ? At(node, "Values that hold HTML run as part of the page. Leave escaping on, and mark what is safe.") : null;
}
