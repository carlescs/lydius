using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Parameters next to each other that each write the same type: (a int, b int).
/// </summary>
[LydiusRule(
    "go/ungrouped-parameters",
    FindingKind.Sast,
    "Parameters that repeat their type",
    Severity.Info,
    "Parameters next to each other that each write the same type: (a int, b int).",
    HelpUri = "https://go.dev/doc/effective_go#names",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class UngroupedParametersRule() : GoNodeRule("parameter_declaration")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Parent is not { } list || !node.Fields("name").Any() || !new[] { "function_declaration", "method_declaration", "func_literal" }.Contains(list.Parent?.Kind))
        {
            return null;
        }

        var parameters = list.NamedChildren.Where(c => c.Kind != "comment").ToList();
        var index = parameters.FindIndex(node.Equals);
        return index > 0 && parameters[index - 1] is { Kind: "parameter_declaration" } before && before.StartLine == node.StartLine && before.Fields("name").Any() && before.Field("type")?.Text == node.Field("type")?.Text
            ? At(node, "Write the type once: (a, b int).") : null;
    }
}
