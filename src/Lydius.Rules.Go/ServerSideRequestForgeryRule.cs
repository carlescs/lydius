using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// HTTP requests and connections of the server to an address that the request names.
/// </summary>
[LydiusRule(
    "go/server-side-request-forgery",
    FindingKind.Sast,
    "Address from the request",
    Severity.High,
    "HTTP requests and connections of the server to an address that the request names.",
    HelpUri = "https://cwe.mitre.org/data/definitions/918.html",
    Group = "Injection")]
public sealed partial class ServerSideRequestForgeryRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (Address(node) is not { } address || !RequestData.IsIn(address) || HostPattern().IsMatch(Strings.Fragments(address)) || RequestData.IsChecked(node, address))
        {
            return null;
        }

        return At(node, "The request can make the server call any address, also inside the network (CWE-918). Take the host from a list of allowed ones.");
    }

    private static GoNode? Address(GoNode call) => G.Called(call) switch
    {
        "net/http.Get" or "net/http.Head" or "net/http.Post" or "net/http.PostForm" => G.Arg(call, 0),
        "net/http.NewRequest" or "net.Dial" or "net.DialTimeout" => G.Arg(call, 1),
        "net/http.NewRequestWithContext" => G.Arg(call, 2),
        null when G.TypeOf(G.Receiver(call)) == "net/http.Client" && G.Name(call) is "Get" or "Head" or "Post" or "PostForm" => G.Arg(call, 0),
        _ => null,
    };

    /// <summary>The code names the host, and the request only what follows it.</summary>
    [GeneratedRegex(@"^\w+://[^/%]+/", RegexOptions.CultureInvariant)]
    private static partial Regex HostPattern();
}
