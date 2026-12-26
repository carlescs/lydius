using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// if x := f(); x { … } where only the condition uses x.
/// </summary>
[LydiusRule(
    "go/narrow-if-variable",
    FindingKind.Sast,
    "Variable only for the condition",
    Severity.Info,
    "if x := f(); x { … } where only the condition uses x.",
    HelpUri = "https://go.dev/doc/effective_go#if",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NarrowIfVariableRule() : GoNodeRule("if_statement")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Field("initializer") is not { Kind: "short_var_declaration" } declaration || G.Items(declaration.Field("left")) is not [{ Kind: "identifier" } name] || node.Field("condition") is not { } condition)
        {
            return null;
        }

        return condition.Descendants("identifier").Append(condition).Count(i => i.Kind == "identifier" && i.Text == name.Text) == 1 && !new[] { node.Field("consequence"), node.Field("alternative") }.OfType<GoNode>().Any(b => G.Uses(b, name).Any())
            ? At(declaration, $"Only the condition uses {name.Text}. Write the value there.") : null;
    }
}
