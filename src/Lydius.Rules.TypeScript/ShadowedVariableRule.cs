using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Variables with the name of a variable or parameter of a function around them.
/// </summary>
[LydiusRule(
    "typescript/shadowed-variable",
    FindingKind.Sast,
    "Variable hides one outside",
    Severity.Low,
    "Variables with the name of a variable or parameter of a function around them.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1117",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ShadowedVariableRule() : TypeScriptNodeRule("variable_declarator")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("name") is not { Kind: "identifier" } name)
        {
            return null;
        }

        var inner = Calls.EnclosingFunction(node);
        for (var outer = inner is null ? null : Calls.EnclosingFunction(inner); outer is not null; outer = Calls.EnclosingFunction(outer))
        {
            if (Ts.Parameters(outer).Exists(p => Ts.ParameterName(p) == name.Text) || Ts.Own(outer).Any(d => d.Kind == "variable_declarator" && d.Field("name")?.Text == name.Text))
            {
                return At(name, $"{name.Text} hides the variable of the same name outside. Rename one.");
            }
        }

        return null;
    }
}
