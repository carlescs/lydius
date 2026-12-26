using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Variables and parameters with an underscore in their name.
/// </summary>
[LydiusRule(
    "go/variable-naming",
    FindingKind.Sast,
    "Variable name with underscores",
    Severity.Low,
    "Variables and parameters with an underscore in their name.",
    HelpUri = "https://go.dev/doc/effective_go#mixed-caps",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class VariableNamingRule() : GoNodeRule("short_var_declaration", "var_spec", "parameter_declaration", "range_clause")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        var names = node.Kind is "short_var_declaration" or "range_clause" ? G.Items(node.Field("left")) : [.. node.Fields("name")];
        return names.Find(n => n.Kind == "identifier" && n.Text.Trim('_').Contains('_', StringComparison.Ordinal)) is { } name ? At(name, $"Go writes names in mixedCaps, without underscores: {name.Text}.") : null;
    }
}
