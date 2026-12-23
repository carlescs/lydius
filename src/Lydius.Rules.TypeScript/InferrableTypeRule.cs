using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>const a: number = 1</c>: the compiler knows.
/// </summary>
[LydiusRule(
    "typescript/inferrable-type",
    FindingKind.Sast,
    "Type that the value already says",
    Severity.Info,
    "const a: number = 1: the compiler knows.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3257",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class InferrableTypeRule() : TypeScriptNodeRule("variable_declarator", "required_parameter", "public_field_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("type")?.Text.TrimStart(':', ' ') is ("string" or "number" or "boolean") and var type && node.Field("value")?.Kind is { } kind && (type, kind) is ("string", "string" or "template_string") or ("number", "number") or ("boolean", "true" or "false") && !node.Children.Any(c => c.Kind == "readonly") ? At(node.Field("type")!, "Leave the type out; the value says it.") : null;
}
