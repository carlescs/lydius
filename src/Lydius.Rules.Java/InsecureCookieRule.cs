using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>setSecure(false)</c>, <c>setHttpOnly(false)</c>, <c>secure(false)</c>, and new cookies of the servlet API that
/// the method never sets as <c>Secure</c> and <c>HttpOnly</c>.
/// </summary>
[LydiusRule(
    "java/insecure-cookie",
    FindingKind.Sast,
    "Cookie without Secure or HttpOnly",
    Severity.Medium,
    "setSecure(false), setHttpOnly(false), secure(false), and new cookies of the servlet API that the method never sets as Secure and HttpOnly.",
    HelpUri = "https://cwe.mitre.org/data/definitions/614.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class InsecureCookieRule() : JavaNodeRule("method_invocation", "object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "method_invocation")
        {
            return TurnsOff(node) ? At(node, "Scripts, or anyone on the network, can read this cookie. Set it to true.") : null;
        }

        if (!J.IsNew(node, "javax.servlet.http.Cookie", "jakarta.servlet.http.Cookie") || node.Parent is not { Kind: "variable_declarator" } variable || J.Arg(node, 1) is { } value && (J.IsNull(value) || J.Text(value)?.Length == 0) || J.Method(node) is not { } method)
        {
            return null;
        }

        var name = variable.Field("name")!.Text;
        var calls = method.Descendants("method_invocation").Where(c => J.Receiver(c)?.Text == name).Select(J.Name).ToHashSet(StringComparer.Ordinal);
        var missing = Setters.Where(c => !calls.Contains(c)).ToList();
        return missing.Count > 0 && !(calls.Contains("setMaxAge") && method.Descendants("method_invocation").Any(c => J.Name(c) == "setMaxAge" && J.Arg(c, 0)?.Text == "0"))
            ? At(node, $"The browser sends this cookie over plain connections or shows it to scripts. Call {string.Join(" and ", missing)} with true.") : null;
    }

    private static readonly string[] Setters = ["setSecure", "setHttpOnly"];

    private static bool TurnsOff(JavaNode call) => J.Arg(call, 0)?.Kind == "false"
        && (J.Name(call) is "setSecure" or "setHttpOnly" || J.Name(call) is "secure" or "httpOnly" && J.Chain(call).Any(c => J.Receiver(c)?.Text == "ResponseCookie"));
}
