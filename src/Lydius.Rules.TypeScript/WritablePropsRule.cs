using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Components whose props type is an inline object with members that are not <c>readonly</c>.
/// </summary>
[LydiusRule(
    "typescript/writable-props",
    FindingKind.Sast,
    "Props that are not read-only",
    Severity.Info,
    "Components whose props type is an inline object with members that are not readonly.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6759",
    Group = "React",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class WritablePropsRule() : TypeScriptNodeRule("required_parameter")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Parent is { } function && Calls.FunctionName(function) is { Length: > 0 } name && char.IsAsciiLetterUpper(name[0]) && node.Field("type")?.NamedChildren.FirstOrDefault() is { Kind: "object_type" } type && type.NamedChildren.Any(m => m.Kind == "property_signature" && !m.Children.Any(c => c.Kind == "readonly")) && Ts.Own(function).Any(n => n.Kind is "jsx_element" or "jsx_self_closing_element")
            ? At(type, "Components must not change their props. Write Readonly<{ … }>.")
            : null;
}
