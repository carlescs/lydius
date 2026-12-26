using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// debug.Stack, or an error with %+v, written to an HTTP response.
/// </summary>
[LydiusRule(
    "go/stack-trace-disclosed",
    FindingKind.Sast,
    "Stack trace in a response",
    Severity.Low,
    "debug.Stack, or an error with %+v, written to an HTTP response.",
    HelpUri = "https://cwe.mitre.org/data/definitions/209.html",
    Group = "Security configuration")]
public sealed class StackTraceDisclosedRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        return WritesResponse(node) && G.Args(node).Any(IsTrace) ? At(node, "The trace tells attackers how the program is made (CWE-209). Log it, and answer with a plain message.") : null;
    }

    private static bool WritesResponse(GoNode call)
    {
        var target = G.Called(call) switch
        {
            "net/http.Error" or "fmt.Fprint" or "fmt.Fprintf" or "fmt.Fprintln" or "io.WriteString" => G.Arg(call, 0),
            null when G.Name(call) is "Write" or "String" or "JSON" or "Data" => G.Receiver(call),
            _ => null,
        };
        return G.TypeOf(target) is "net/http.ResponseWriter" or "github.com/gin-gonic/gin.Context" or "github.com/labstack/echo/v4.Context";
    }

    private static bool IsTrace(GoNode argument) => argument.Descendants("call_expression").Append(argument).Any(c => G.Calls(c, "runtime/debug.Stack"))
        || G.Text(argument)?.Contains("%+v", StringComparison.Ordinal) == true && argument.Parent?.NamedChildren.Any(a => a.Text == "err") == true
        || G.Unwrap(argument) is { Kind: "identifier" } name && G.Values(name).Any(v => G.Calls(G.Unwrap(v), "runtime/debug.Stack"));
}
