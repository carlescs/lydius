using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// http.Cookie, gorilla sessions and gin's SetCookie without Secure or HttpOnly.
/// </summary>
[LydiusRule(
    "go/insecure-cookie",
    FindingKind.Sast,
    "Cookie without Secure or HttpOnly",
    Severity.Medium,
    "http.Cookie, gorilla sessions and gin's SetCookie without Secure or HttpOnly.",
    HelpUri = "https://cwe.mitre.org/data/definitions/614.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class InsecureCookieRule() : GoNodeRule("composite_literal", "call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Kind == "call_expression")
        {
            return G.Name(node) == "SetCookie" && G.Args(node) is [_, _, var age, _, _, var secure, var httpOnly] && G.Integer(age) is not < 0 && (secure.Kind == "false" || httpOnly.Kind == "false")
                ? At(node, Message(secure.Kind == "false", httpOnly.Kind == "false")) : null;
        }

        if (node.Tree.Resolve(node.Field("type")) is not ("net/http.Cookie" or "github.com/gorilla/sessions.Options") || IsRemoval(node) || !G.Keyed(node).Any())
        {
            return null;
        }

        var missesSecure = IsOff(node, "Secure");
        var missesHttpOnly = IsOff(node, "HttpOnly");
        return missesSecure || missesHttpOnly ? At(node, Message(missesSecure, missesHttpOnly)) : null;
    }

    private static string Message(bool secure, bool httpOnly) => (secure, httpOnly) switch
    {
        (true, true) => "The cookie is sent over http and scripts can read it (CWE-614, CWE-1004). Set Secure and HttpOnly.",
        (true, false) => "The cookie is also sent over http (CWE-614). Set Secure.",
        _ => "Scripts of the page can read the cookie (CWE-1004). Set HttpOnly.",
    };

    /// <summary>Not set, or false; a field set later on the same variable counts as set.</summary>
    private static bool IsOff(GoNode literal, string field)
    {
        if (G.FieldValue(literal, field) is { } value)
        {
            return value.Kind == "false";
        }

        return G.Function(literal) is not { } function || !function.Descendants("assignment_statement").Any(a => G.Items(a.Field("left")).Exists(t => t.Kind == "selector_expression" && t.Field("field")?.Text == field));
    }

    /// <summary>A cookie that is deleted, or one of a request.</summary>
    private static bool IsRemoval(GoNode literal) => G.Integer(G.FieldValue(literal, "MaxAge")) is < 0 || literal.Ancestors().TakeWhile(a => !G.IsFunction(a)).Any(a => G.Name(a) == "AddCookie");
}
