using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Outputs called <c>click</c>, <c>change</c>, <c>input</c>…, for which handlers run twice, or starting with
/// <c>on</c>.
/// </summary>
[LydiusRule(
    "typescript/output-naming",
    FindingKind.Sast,
    "Output named like a DOM event, or on…",
    Severity.Low,
    "Outputs called click, change, input…, for which handlers run twice, or starting with on.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7651",
    Group = "Angular",
    IsCodeSmell = true)]
public sealed class OutputNamingRule() : TypeScriptNodeRule("public_field_definition")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("name")?.Text is { } name && (node.Field("value") is { Kind: "call_expression" } call && Ts.Callee(call) == "output" || node.NamedChildren.Any(c => c.Kind == "decorator" && c.Text.StartsWith("@Output(", StringComparison.Ordinal))) && (Events.Contains(name) || name is ['o', 'n', >= 'A' and <= 'Z', ..]))
        {
            return At(node.Field("name")!, Events.Contains(name) ? "Handlers also run for the DOM event of this name. Use another." : "The template already says on, with its parentheses. Leave it out.");
        }

        return null;
    }

    private static readonly HashSet<string> Events = new(StringComparer.Ordinal) { "click", "change", "input", "submit", "focus", "blur", "keydown", "keyup", "keypress", "select", "scroll", "load", "error", "close", "reset", "toggle", "drag", "drop", "copy", "paste", "wheel", "cancel", "invalid" };
}
