using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// t.Fatal, t.FailNow and t.Skip in a goroutine: they end that goroutine, not the test.
/// </summary>
[LydiusRule(
    "go/fatal-in-goroutine",
    FindingKind.Sast,
    "Test ended from another goroutine",
    Severity.Medium,
    "t.Fatal, t.FailNow and t.Skip in a goroutine: they end that goroutine, not the test.",
    HelpUri = "https://pkg.go.dev/testing#T.FailNow",
    Group = "Tests")]
public sealed class FatalInGoroutineRule() : GoNodeRule("call_expression")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        if (G.Name(node) is not ("Fatal" or "Fatalf" or "FailNow" or "Skip" or "Skipf" or "SkipNow") || G.TypeOf(G.Receiver(node)) is not ("testing.T" or "testing.B" or "testing.F" or "testing.TB"))
        {
            return null;
        }

        return G.Function(node) is { Kind: "func_literal" } literal && literal.Parent is { Kind: "call_expression", Parent.Kind: "go_statement" } && !G.Parameters(literal).Any(p => p.Name.Text == G.Receiver(node)!.Text && p.Type is not null && G.TypeName(p.Type) == "testing.T")
            ? At(node, $"This ends the goroutine, and the test goes on. Call t.Error and return, or send the error to the test.") : null;
    }
}
