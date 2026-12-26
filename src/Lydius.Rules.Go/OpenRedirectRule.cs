using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Redirects to an address that the request names.
/// </summary>
[LydiusRule(
    "go/open-redirect",
    FindingKind.Sast,
    "Open redirect",
    Severity.Medium,
    "Redirects to an address that the request names.",
    HelpUri = "https://cwe.mitre.org/data/definitions/601.html",
    Group = "Injection")]
public sealed partial class OpenRedirectRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (Target(node) is not { } target || !RequestData.IsIn(target, withUrl: false) || OwnSite().IsMatch(Strings.Fragments(target)) || RequestData.IsChecked(node, target))
        {
            return null;
        }

        return At(node, "A link to this site can send people to any other (CWE-601). Accept only paths of this site, or a list of allowed hosts.");
    }

    private static GoNode? Target(GoNode call)
    {
        if (G.Calls(call, "net/http.Redirect"))
        {
            return G.Arg(call, 2);
        }

        return G.Name(call) switch
        {
            "Redirect" when G.Args(call) is [_, { } url] => url,
            "Set" when G.Name(G.Receiver(call)) == "Header" && G.Text(G.Arg(call, 0)) == "Location" => G.Arg(call, 1),
            _ => null,
        };
    }

    /// <summary>The code names the host, or that it is a path of this site.</summary>
    [GeneratedRegex(@"^(?:\w+://[^/%]+/|/[^/%\\]|/$)", RegexOptions.CultureInvariant)]
    private static partial Regex OwnSite();
}
