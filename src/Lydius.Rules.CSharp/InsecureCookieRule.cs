using System.Text.RegularExpressions;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Cookies that scripts can read or that travel over plain HTTP (CWE-614, CWE-1004):
/// <list type="bullet">
/// <item><c>HttpOnly = false</c> or <c>Secure = false</c> on <c>CookieOptions</c>, <c>CookieBuilder</c> or
/// <c>HttpCookie</c>, and <c>CookieSecurePolicy.None</c> or <c>HttpOnlyPolicy.None</c> on cookie settings;</item>
/// <item>a session, authentication or token cookie (by its constant name) appended with
/// <c>Response.Cookies.Append</c> without options that set both <c>HttpOnly</c> and <c>Secure</c>.</item>
/// </list>
/// Options whose values the rule cannot see (a parameter, a field, a factory) are not reported.
/// </summary>
[LydiusRule(
    "csharp/insecure-cookie",
    FindingKind.Sast,
    "Insecure cookie",
    Severity.Medium,
    "Cookies set with HttpOnly or Secure turned off, and session or token cookies appended without both flags.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1004.html",
    Group = "Authentication and sessions",
    IsSecurityHotspot = true)]
public sealed partial class InsecureCookieRule : ICSharpRule
{
    private static readonly string[] Flags = ["HttpOnly", "Secure"];

    private static readonly HashSet<string> CookieTypes = new(StringComparer.Ordinal)
    {
        "CookieOptions", "CookieBuilder", "RequestPathBaseCookieBuilder", "HttpCookie", "CookiePolicyOptions",
    };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            var match = node switch
            {
                AssignmentExpressionSyntax => Downgrade(node, model, ct),
                InvocationExpressionSyntax invocation => SensitiveAppend(invocation, model, ct),
                _ => null,
            };
            if (match is not null)
            {
                yield return match;
            }
        }
    }

    /// <summary><c>HttpOnly = false</c>, <c>Secure = false</c>, <c>SecurePolicy = CookieSecurePolicy.None</c>, <c>HttpOnly = HttpOnlyPolicy.None</c>.</summary>
    private static RuleMatch? Downgrade(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        if (MemberAssignment.Of(node, model, ct) is not { } assignment)
        {
            return null;
        }

        var onCookie = assignment.OwnerTypes.Any(t => CookieTypes.Contains(t.Name));
        var flag = assignment.Name switch
        {
            "HttpOnly" when onCookie && MemberAssignment.IsFalse(assignment.Value, model, ct) => "HttpOnly",
            "Secure" when onCookie && MemberAssignment.IsFalse(assignment.Value, model, ct) => "Secure",
            "SecurePolicy" or "Secure" when IsEnumNone(assignment.Value, "CookieSecurePolicy") => "Secure",
            "HttpOnly" when IsEnumNone(assignment.Value, "HttpOnlyPolicy") => "HttpOnly",
            _ => null,
        };
        return flag is null ? null : new RuleMatch(assignment.Node, Message(flag));
    }

    private static bool IsEnumNone(ExpressionSyntax value, string enumName) =>
        value is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "None", Expression: var type }
        && TypeRef.FromSyntax(type) is { Name: var name } && name == enumName;

    /// <summary><c>Response.Cookies.Append("session", value)</c> without both flags.</summary>
    private static RuleMatch? SensitiveAppend(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (invocation.Expression is not MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Append", Expression: var cookies }
            || MemberAssignment.NameOf(cookies) != "Cookies"
            || invocation.ArgumentList.Arguments is not { Count: >= 2 } arguments || arguments[0] is not { } name
            || model.GetConstantValue(name.Expression, ct) is not { HasValue: true, Value: string cookie } || !SensitiveName().IsMatch(cookie))
        {
            return null;
        }

        if (arguments.Count == 2)
        {
            return new RuleMatch(invocation, $"The \"{cookie}\" cookie is set without options, so it is readable by scripts and sent over plain HTTP (CWE-1004, CWE-614). Pass a CookieOptions with HttpOnly = true and Secure = true.");
        }

        if (Initializer(arguments[2].Expression, model, ct) is not { } options)
        {
            return null;
        }

        var set = options.Expressions.OfType<AssignmentExpressionSyntax>()
            .Where(a => a.Right.IsKind(SyntaxKind.TrueLiteralExpression))
            .Select(a => MemberAssignment.NameOf(a.Left)).ToHashSet(StringComparer.Ordinal);
        var missing = Flags.Where(f => !set.Contains(f)).ToList();
        if (missing.Count == 0)
        {
            return null;
        }

        var risk = missing.Contains("HttpOnly") ? "scripts can read it" : "it is sent over plain HTTP";
        return new RuleMatch(invocation, $"The \"{cookie}\" cookie is set without {string.Join(" and ", missing)} = true, so {risk} (CWE-1004, CWE-614). Set HttpOnly = true and Secure = true.");
    }

    /// <summary>The initializer of <c>new CookieOptions { … }</c>, written in place or in a local; null when none is visible.</summary>
    private static InitializerExpressionSyntax? Initializer(ExpressionSyntax options, SemanticModel model, CancellationToken ct)
    {
        if (options is IdentifierNameSyntax id && model.GetSymbolInfo(id, ct).Symbol is ILocalSymbol local)
        {
            var values = StringFlow.Assignments(local, id, model, ct).ToList();
            // A local changed after its creation (options.Secure = true) is out of reach: skip it.
            var scope = id.FirstAncestorOrSelf<MemberDeclarationSyntax>();
            if (values is not [var only] || scope is null || scope.DescendantNodes().OfType<AssignmentExpressionSyntax>()
                .Any(a => a.Left is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax target } && target.Identifier.ValueText == id.Identifier.ValueText))
            {
                return null;
            }

            options = only;
        }

        return options is BaseObjectCreationExpressionSyntax creation ? creation.Initializer ?? EmptyInitializer : null;
    }

    private static readonly InitializerExpressionSyntax EmptyInitializer =
        SyntaxFactory.InitializerExpression(SyntaxKind.ObjectInitializerExpression);

    private static string Message(string flag) => flag == "HttpOnly"
        ? "This cookie is not HttpOnly, so any script on the page, an injected one included, can read it (CWE-1004). Leave HttpOnly on unless scripts must read the cookie."
        : "This cookie is not Secure, so the browser also sends it over plain HTTP, where anyone on the network can read it (CWE-614). Set Secure (CookieSecurePolicy.Always).";

    [GeneratedRegex(@"session|token|auth|jwt|refresh|remember|(^|[-_.])sid($|[-_.])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SensitiveName();
}
