using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// bytes.Compare(a, b) == 0, which bytes.Equal says shorter and faster.
/// </summary>
[LydiusRule(
    "go/bytes-compare-equality",
    FindingKind.Sast,
    "bytes.Compare for equality",
    Severity.Info,
    "bytes.Compare(a, b) == 0, which bytes.Equal says shorter and faster.",
    HelpUri = "https://pkg.go.dev/bytes#Equal",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class BytesCompareEqualityRule() : GoNodeRule("binary_expression")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        G.Op(node) is "==" or "!=" && G.Calls(G.Inner(node.Field("left")!), "bytes.Compare") && G.Integer(node.Field("right")) == 0
            ? At(node, $"Write {(G.Op(node) == "!=" ? "!" : string.Empty)}bytes.Equal(a, b).") : null;
}
