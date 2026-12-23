using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>useState</c> results not taken apart as <c>[value, setValue]</c>.
/// </summary>
[LydiusRule(
    "typescript/state-naming",
    FindingKind.Sast,
    "useState without its usual names",
    Severity.Info,
    "useState results not taken apart as [value, setValue].",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6754",
    Group = "React",
    IsCodeSmell = true)]
public sealed class StateNamingRule() : TypeScriptNodeRule("variable_declarator")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("value") is { Kind: "call_expression" } call && Ts.Callee(call) is "useState" or "React.useState" && node.Field("name") is { } name && (name.Kind == "array_pattern" ? name.NamedChildren.ToList() is [{ Kind: "identifier" } value, { Kind: "identifier" } setter] && !setter.Text.Equals("set" + value.Text.TrimStart('_'), StringComparison.OrdinalIgnoreCase) && !(value.Text.StartsWith("is", StringComparison.Ordinal) && setter.Text.Equals("set" + value.Text[2..], StringComparison.OrdinalIgnoreCase)) : name.Kind == "identifier"))
        {
            return At(name, "Readers expect [value, setValue].");
        }

        return null;
    }
}
