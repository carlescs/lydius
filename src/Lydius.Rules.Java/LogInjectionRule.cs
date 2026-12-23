using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Logger calls with <c>request.getParameter(…)</c> or <c>getHeader(…)</c> as an argument: line breaks in it make
/// false entries.
/// </summary>
[LydiusRule(
    "java/log-injection",
    FindingKind.Sast,
    "Request value written to the log",
    Severity.Medium,
    "Logger calls with request.getParameter(…) or getHeader(…) as an argument: line breaks in it make false entries.",
    HelpUri = "https://cwe.mitre.org/data/definitions/117.html",
    Group = "Security",
    IsSecurityHotspot = true,
    EnabledByDefault = false)]
public sealed class LogInjectionRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "info" or "warn" or "error" or "debug" or "trace" && J.Receiver(node)?.Text.ToUpperInvariant() is "LOG" or "LOGGER" or "THIS.LOG" or "THIS.LOGGER" && J.Args(node).SelectMany(a => a.Descendants("method_invocation").Append(a)).FirstOrDefault(c => J.Name(c) is "getParameter" or "getHeader" or "getQueryString" && J.Is(J.Receiver(c), "javax.servlet.http.HttpServletRequest", "jakarta.servlet.http.HttpServletRequest")) is { } value ? At(value, "Line breaks in it make false entries (CWE-117). Remove them first.") : null;
}
