using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>this.props</c> and <c>this.state</c> in a component that is a function: <c>this</c> is <c>undefined</c>.
/// </summary>
[LydiusRule(
    "typescript/this-in-function-component",
    FindingKind.Sast,
    "this in a function component",
    Severity.High,
    "this.props and this.state in a component that is a function: this is undefined.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6757",
    Group = "React")]
public sealed class ThisInFunctionComponentRule() : TypeScriptNodeRule("member_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Text is "this.props" or "this.state" && Calls.EnclosingFunction(node) is { } function && !node.Ancestors().Any(a => a.Kind is "class_body" or "object") && node.Ancestors().Where(Calls.IsFunction).Last() is { } outer && Calls.FunctionName(outer) is { Length: > 0 } name && char.IsAsciiLetterUpper(name[0]) && Ts.Own(outer).Any(n => n.Kind is "jsx_element" or "jsx_self_closing_element"))
        {
            return At(node, $"A function component has no this. Use the parameter of {(function.Equals(outer) ? name : outer.Field("name")?.Text ?? name)}.");
        }

        return null;
    }
}
