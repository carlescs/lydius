using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// InterfaceData of reflect.Value, which is deprecated and gives words that mean nothing.
/// </summary>
[LydiusRule(
    "go/interface-data",
    FindingKind.Sast,
    "reflect's InterfaceData",
    Severity.Medium,
    "InterfaceData of reflect.Value, which is deprecated and gives words that mean nothing.",
    HelpUri = "https://pkg.go.dev/reflect#Value.InterfaceData",
    Group = "Reliability")]
public sealed class InterfaceDataRule() : GoNodeRule("call_expression")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        G.Name(node) == "InterfaceData" && G.Args(node).Count == 0 && node.Tree.Imports.Values.Contains("reflect") ? At(node, "The words have no defined meaning, and the method is deprecated. Use Interface or Elem.") : null;
}
