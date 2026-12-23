using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>@Input('other')</c>, <c>@Output('other')</c> and <c>alias:</c> options.
/// </summary>
[LydiusRule(
    "typescript/aliased-binding",
    FindingKind.Sast,
    "Input or output with another name outside",
    Severity.Info,
    "@Input('other'), @Output('other') and alias: options.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7649",
    Group = "Angular",
    IsCodeSmell = true)]
public sealed class AliasedBindingRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) is "Input" or "Output" && node.Parent?.Kind == "decorator" && Ts.Args(node) is [{ } argument] && (argument.Kind == "string" || Ts.Option(argument, "alias") is not null) && !IsSelector(node, argument) || Ts.Callee(node) is "input" or "output" or "input.required" or "model" && Ts.Args(node).Exists(a => Ts.Option(a, "alias") is not null) && node.Parent?.Kind is "public_field_definition" ? At(node, "The template and the class use two names for one thing. Use the same.") : null;

    /// <summary>A directive's main input takes the name of its selector.</summary>
    private static bool IsSelector(TsNode node, TsNode argument) => node.Ancestors().FirstOrDefault(a => a.Kind == "class_declaration") is { } type && Ts.Option(Ts.DecoratorArgument(Ts.Decorator(type, "Directive")), "selector")?.Text.Contains(argument.Text.Trim('\'', '"'), StringComparison.Ordinal) == true;
}
