using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Cookies that scripts can read or that travel over plain HTTP (CWE-1004, CWE-614):
/// <list type="bullet">
/// <item><c>httpOnly: false</c> or <c>secure: false</c> in the options of <c>res.cookie</c>, <c>express-session</c>'s
/// <c>cookie</c> or <c>cookie-session</c>;</item>
/// <item>a session, authentication or token cookie (by its constant name) set with <c>res.cookie</c> without options
/// that turn on both <c>httpOnly</c> and <c>secure</c>.</item>
/// </list>
/// Values computed at run time (<c>secure: process.env.NODE_ENV === 'production'</c>) and options the rule cannot see
/// are not reported.
/// </summary>
[LydiusRule(
    "typescript/insecure-cookie",
    FindingKind.Sast,
    "Insecure cookie",
    Severity.Medium,
    "Cookies set with httpOnly or secure turned off, and session or token cookies set with res.cookie without both flags.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1004.html",
    Group = "Authentication and sessions",
    IsSecurityHotspot = true)]
public sealed partial class InsecureCookieRule : ITypeScriptRule
{
    private static readonly HashSet<string> SessionModules = new(StringComparer.Ordinal) { "express-session", "cookie-session" };

    private static readonly string[] Flags = ["httpOnly", "secure"];

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("call_expression"))
        {
            ct.ThrowIfCancellationRequested();
            var arguments = StringFlow.Arguments(call);
            if (Calls.CalleeName(call) == "cookie" && Calls.Receiver(call) is not null && arguments.Count >= 2)
            {
                if (CookieCall(call, arguments) is { } match)
                {
                    yield return match;
                }
            }
            else if (SessionCall(tree, call, arguments) is { } match)
            {
                yield return match;
            }
        }
    }

    /// <summary>A flag turned off in the cookie settings of <c>express-session</c> or <c>cookie-session</c>.</summary>
    private static TsRuleMatch? SessionCall(TsSyntaxTree tree, TsNode call, IReadOnlyList<TsNode> arguments)
    {
        if (call.Field("function") is not { } callee || tree.Resolve(callee) is not { } target || !SessionModules.Contains(target.Module)
            || arguments.Count == 0 || arguments[0] is not { Kind: "object" } settings)
        {
            return null;
        }

        var cookie = target.Module == "express-session" ? Property(settings, "cookie") : settings;
        return cookie is { Kind: "object" } && TurnedOff(cookie) is { } off ? new TsRuleMatch(off, Message(Calls.Name(off.Field("key")!)!)) : null;
    }

    private static TsRuleMatch? CookieCall(TsNode call, IReadOnlyList<TsNode> arguments)
    {
        var options = arguments.Count > 2 ? Visible(arguments[2]) : null;
        if (options is not null && TurnedOff(options) is { } off)
        {
            return new TsRuleMatch(off, Message(Calls.Name(off.Field("key")!)!));
        }

        if (TsSyntaxTree.StringValue(arguments[0]) is not { } name || !SensitiveName().IsMatch(name) || arguments.Count > 2 && options is null)
        {
            return null;
        }

        var missing = Flags.Where(f => options is null || Property(options, f) is not { Kind: "true" } && !IsComputed(Property(options, f))).ToList();
        if (missing.Count == 0)
        {
            return null;
        }

        var risk = missing.Contains("httpOnly") ? "scripts can read it" : "it is also sent over plain HTTP";
        return new TsRuleMatch(
            call,
            $"The '{name}' cookie is set without {string.Join(" and ", missing.Select(m => m + ": true"))}, so {risk} (CWE-1004, CWE-614). Pass {{ httpOnly: true, secure: true, sameSite: 'lax' }}.");
    }

    /// <summary>An object literal, written in place or in a variable given only that value.</summary>
    private static TsNode? Visible(TsNode options)
    {
        options = TsSyntaxTree.Unwrap(options);
        if (options.Kind == "identifier" && StringFlow.Values(options) is [var only])
        {
            options = TsSyntaxTree.Unwrap(only);
        }

        return options.Kind == "object" && !options.NamedChildren.Any(c => c.Kind == "spread_element") ? options : null;
    }

    /// <summary>A value that is not a literal (<c>secure: isProduction</c>): the rule cannot tell, so it counts as set.</summary>
    private static bool IsComputed(TsNode? value) => value is not null && value.Kind is not ("true" or "false" or "undefined" or "null");

    /// <summary>The <c>httpOnly: false</c> or <c>secure: false</c> pair of an options object.</summary>
    private static TsNode? TurnedOff(TsNode options) => options.NamedChildren.FirstOrDefault(p =>
        p.Kind == "pair" && p.Field("key") is { } key && Calls.Name(key) is "httpOnly" or "secure" && p.Field("value") is { Kind: "false" });

    private static TsNode? Property(TsNode options, string name) => options.NamedChildren
        .Where(p => p.Kind == "pair" && p.Field("key") is { } key && Calls.Name(key) == name)
        .Select(p => p.Field("value") is { } v ? TsSyntaxTree.Unwrap(v) : null).FirstOrDefault();

    private static string Message(string flag) => flag == "httpOnly"
        ? "httpOnly: false lets any script on the page, an injected one included, read this cookie (CWE-1004). Leave httpOnly on unless scripts must read it."
        : "secure: false lets the browser send this cookie over plain HTTP, where anyone on the network can read it (CWE-614). Set secure: true (behind a proxy, also app.set('trust proxy', 1)).";

    [GeneratedRegex(@"session|token|auth|jwt|refresh|remember|(^|[-_.])sid($|[-_.])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SensitiveName();
}
