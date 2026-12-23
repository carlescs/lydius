using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>{ a: a }</c> and <c>{ f: function () { … } }</c>, which have a shorter form.
/// </summary>
[LydiusRule(
    "typescript/object-shorthand",
    FindingKind.Sast,
    "Property written twice",
    Severity.Info,
    "{ a: a } and { f: function () { … } }, which have a shorter form.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3498",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ObjectShorthandRule() : TypeScriptNodeRule("pair")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("key") is { Kind: "property_identifier" } key && node.Field("value") is { } value && (value is { Kind: "identifier" } && value.Text == key.Text || value.Kind == "function_expression" && value.Field("name") is null))
        {
            return At(node, $"Write {key.Text}{(value.Kind == "identifier" ? string.Empty : "() { … }")}.");
        }

        return null;
    }
}
