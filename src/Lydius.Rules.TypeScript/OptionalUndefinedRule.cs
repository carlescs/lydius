using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>name?: T | undefined</c>: <c>?</c> already allows it (unless <c>exactOptionalPropertyTypes</c> is on).
/// </summary>
[LydiusRule(
    "typescript/optional-undefined",
    FindingKind.Sast,
    "Optional property that also allows undefined",
    Severity.Info,
    "name?: T | undefined: ? already allows it (unless exactOptionalPropertyTypes is on).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4782",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class OptionalUndefinedRule() : TypeScriptNodeRule("property_signature", "public_field_definition")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Children.Any(c => c.Kind == "?") && node.Field("type") is { } type && type.NamedChildren.FirstOrDefault() is { Kind: "union_type" } union && union.NamedChildren.Any(t => t.Text == "undefined") ? At(union, "The ? already allows undefined. Remove one of them.") : null;
}
