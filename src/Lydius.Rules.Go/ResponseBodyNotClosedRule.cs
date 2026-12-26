using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Responses of net/http whose body the function never closes, so their connections are not used again.
/// </summary>
[LydiusRule(
    "go/response-body-not-closed",
    FindingKind.Sast,
    "Response body not closed",
    Severity.Medium,
    "Responses of net/http whose body the function never closes, so their connections are not used again.",
    HelpUri = "https://pkg.go.dev/net/http#Client.Do",
    Group = "Reliability")]
public sealed class ResponseBodyNotClosedRule() : GoNodeRule("short_var_declaration", "assignment_statement")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (G.Items(node.Field("right")) is not [{ Kind: "call_expression" } call] || !IsRequest(call) || G.Items(node.Field("left")) is not [{ Kind: "identifier" } response, ..] || G.Function(node) is not { } function)
        {
            return null;
        }

        if (response.Text == "_")
        {
            return At(call, "The body of the response is never closed, so the connection stays open. Keep the response and close its body.");
        }

        var uses = G.Uses(function, response).ToList();
        var isClosed = uses.Exists(u => u.Parent is { Kind: "selector_expression" } body && body.Field("field")?.Text == "Body" && (body.Parent is { Kind: "selector_expression" } close && close.Field("field")?.Text == "Close" || IsGivenAway(body)));
        return isClosed || uses.Exists(u => u.StartIndex > node.EndIndex && G.Escapes(u)) ? null : At(call, $"The connection stays open until the body is closed. Add defer {response.Text}.Body.Close() after the error check.");
    }

    private static bool IsRequest(GoNode call) => G.Calls(call, "net/http.Get", "net/http.Head", "net/http.Post", "net/http.PostForm")
        || G.Name(call) is "Do" or "Get" or "Head" or "Post" or "PostForm" && G.Receiver(call) is { } client && (G.TypeOf(client) == "net/http.Client" || client.Tree.Resolve(client) == "net/http.DefaultClient");

    /// <summary>The body is returned or stored, or given to a function of this package that may close it; readers such as io.ReadAll do not.</summary>
    private static bool IsGivenAway(GoNode body) => G.Escapes(body) && (body.Parent is not { Kind: "argument_list" } arguments || G.Called(arguments.Parent) is null && G.Name(arguments.Parent) is "" or [>= 'a' and <= 'z', ..]);
}
