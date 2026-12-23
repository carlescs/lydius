using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Components created in the body of another: each render makes a new type, and its state is lost.
/// </summary>
[LydiusRule(
    "typescript/nested-component",
    FindingKind.Sast,
    "Component declared inside another",
    Severity.Medium,
    "Components created in the body of another: each render makes a new type, and its state is lost.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6478",
    Group = "React",
    IsCodeSmell = true)]
public sealed class NestedComponentRule() : TypeScriptNodeRule("function_declaration", "variable_declarator")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("name") is { Kind: "identifier" } name && char.IsAsciiLetterUpper(name.Text[0]) && (node.Kind == "function_declaration" ? node : node.Field("value")) is { } function && Calls.IsFunction(function) && HasJsx(function) && Calls.EnclosingFunction(node) is { } outer && Calls.FunctionName(outer) is { Length: > 0 } outerName && char.IsAsciiLetterUpper(outerName[0]) && HasJsx(outer))
        {
            return At(name, $"Each render of {outerName} makes a new {name.Text}, whose state is lost. Move it out.");
        }

        return null;
    }

    private static bool HasJsx(TsNode function) => Ts.Own(function).Any(n => n.Kind is "jsx_element" or "jsx_self_closing_element");
}
