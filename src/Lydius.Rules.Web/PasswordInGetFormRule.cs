using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Forms with a password field that the browser submits with GET (no <c>method</c>, or <c>method="get"</c>): the
/// password ends up in the URL, and from there in the history, server and proxy logs and <c>Referer</c> headers.
/// Forms that a script submits (Angular's <c>(ngSubmit)</c> and <c>[formGroup]</c>, Vue's <c>@submit</c>, any bound
/// attribute or event binding) and forms with a bound <c>method</c> are left out.
/// </summary>
[LydiusRule(
    "html/password-in-get-form",
    FindingKind.Sast,
    "Password sent in the URL",
    Severity.Medium,
    "Forms with a password field that are submitted with GET, which puts the password in the URL.",
    HelpUri = "https://cwe.mitre.org/data/definitions/598.html",
    Group = "Security")]
public sealed class PasswordInGetFormRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var reported = new HashSet<WebNode>();
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (element.TagName != "input" || !string.Equals(element.Value("type"), "password", StringComparison.OrdinalIgnoreCase)
                || element.Ancestors().FirstOrDefault(a => a.TagName == "form") is not { } form
                || !SubmitsWithGet(form) || !reported.Add(form.Node))
            {
                continue;
            }

            yield return new WebRuleMatch(
                form.Tag,
                $"This form has a password field (line {element.Tag.StartLine}) and is submitted with GET, so the password ends up in the URL, the browser history and server logs (CWE-598). Add method=\"post\".");
        }
    }

    private static bool SubmitsWithGet(HtmlElement form)
    {
        if (form.Attributes.Any(a => IsScripted(a.Name)))
        {
            return false;
        }

        var method = form.Value("method");
        return method is null || method.Length == 0 || string.Equals(method, "get", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Bindings and event handlers: <c>[x]</c>, <c>(x)</c>, <c>:x</c>, <c>@x</c>, <c>v-x</c>, <c>bind-x</c>, <c>on-x</c>, <c>onsubmit</c>.</summary>
    private static bool IsScripted(string name) =>
        name.Length > 0 && name[0] is '[' or '(' or ':' or '@' or '*' or '#'
        || name.StartsWith("v-", StringComparison.OrdinalIgnoreCase) || name.StartsWith("bind-", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("on-", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "onsubmit", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("ng", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "formGroup", StringComparison.OrdinalIgnoreCase);
}
