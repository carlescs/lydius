using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// HTML written into the page without escaping, from a value that is not a constant:
/// <list type="bullet">
/// <item><c>innerHTML</c> and <c>outerHTML</c> assignments, <c>insertAdjacentHTML</c>, <c>document.write</c>/<c>writeln</c>;</item>
/// <item>React's <c>dangerouslySetInnerHTML={{ __html: … }}</c>;</item>
/// <item>Angular's <c>DomSanitizer.bypassSecurityTrust*</c>, which turns sanitizing off.</item>
/// </list>
/// A value built at run time (template, concatenation) is High; any other value that is not a constant (a variable,
/// a property) is Medium, as its origin is unknown. A value passed through a function whose name says it sanitizes
/// or escapes (<c>DOMPurify.sanitize</c>, <c>escapeHtml</c>), or through a Trusted Types policy, is not reported.
/// </summary>
[LydiusRule(
    "typescript/xss",
    FindingKind.Sast,
    "Cross-site scripting",
    Severity.High,
    "Values that are not constants written as HTML: innerHTML, outerHTML, insertAdjacentHTML, document.write, React's dangerouslySetInnerHTML and Angular's bypassSecurityTrust* (Medium unless the value is built at run time).",
    HelpUri = "https://cwe.mitre.org/data/definitions/79.html",
    Group = "Injection")]
public sealed class XssRule : ITypeScriptRule
{
    private static readonly HashSet<string> HtmlProperties = new(StringComparer.Ordinal) { "innerHTML", "outerHTML" };

    private static readonly HashSet<string> BypassMethods = new(StringComparer.Ordinal)
    {
        "bypassSecurityTrustHtml", "bypassSecurityTrustScript", "bypassSecurityTrustStyle", "bypassSecurityTrustUrl", "bypassSecurityTrustResourceUrl",
    };

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Root.Descendants())
        {
            var (value, sink) = node.Kind switch
            {
                "assignment_expression" or "augmented_assignment_expression" => Assignment(node),
                "call_expression" => Call(node),
                "jsx_attribute" => DangerouslySetInnerHtml(node),
                _ => default,
            };

            if (value is null || sink is null || StringFlow.IsConstant(value) || IsSanitized(value))
            {
                continue;
            }

            if (StringFlow.HowBuilt(value) is { } how)
            {
                yield return new TsRuleMatch(
                    node,
                    $"HTML written by {sink} is built with {how} (CWE-79): markup or script in the values runs in the page. Set textContent, or sanitize the HTML (DOMPurify).");
            }
            else
            {
                yield return new TsRuleMatch(
                    node,
                    $"{sink} writes a value that is not a constant as HTML (CWE-79). Unless it is trusted markup, set textContent or sanitize it (DOMPurify).",
                    Severity.Medium);
            }
        }
    }

    /// <summary><c>el.innerHTML = value</c> and <c>el.innerHTML += value</c>.</summary>
    private static (TsNode?, string?) Assignment(TsNode node) =>
        node.Field("left") is { Kind: "member_expression" } left && left.Field("property")?.Text is { } property && HtmlProperties.Contains(property)
            ? (node.Field("right"), property)
            : default;

    private static (TsNode?, string?) Call(TsNode call)
    {
        if (call.Field("function") is not { Kind: "member_expression" } callee || callee.Field("property")?.Text is not { } method)
        {
            return default;
        }

        var arguments = StringFlow.Arguments(call);
        return method switch
        {
            "insertAdjacentHTML" when arguments.Count > 1 => (arguments[1], "insertAdjacentHTML"),
            "write" or "writeln" when callee.Field("object")?.Text is "document" or "window.document" && arguments.Count > 0
                => (arguments[0], $"document.{method}"),
            _ when BypassMethods.Contains(method) && arguments.Count > 0 => (arguments[0], method),
            _ => default,
        };
    }

    /// <summary><c>dangerouslySetInnerHTML={{ __html: value }}</c>.</summary>
    private static (TsNode?, string?) DangerouslySetInnerHtml(TsNode attribute)
    {
        if (attribute.NamedChildren.FirstOrDefault() is not { Text: "dangerouslySetInnerHTML" }
            || attribute.NamedChildren.Skip(1).FirstOrDefault() is not { Kind: "jsx_expression" } expression
            || expression.NamedChildren.FirstOrDefault() is not { Kind: "object" } options)
        {
            return default;
        }

        var html = options.NamedChildren.FirstOrDefault(p => p.Kind == "pair" && p.Field("key")?.Text is "__html" or "'__html'" or "\"__html\"");
        return (html?.Field("value"), "dangerouslySetInnerHTML");
    }

    /// <summary>
    /// A call to something that says it sanitizes or escapes, possibly through a variable, or a template or
    /// concatenation whose every part is either a constant or sanitized.
    /// </summary>
    private static bool IsSanitized(TsNode value, int depth = 0)
    {
        value = TsSyntaxTree.Unwrap(value);
        if (depth > 3)
        {
            return false;
        }

        return value.Kind switch
        {
            "call_expression" => value.Field("function") is { } callee && SaysSafe(callee.Text),
            "identifier" => StringFlow.Values(value).ToList() is { Count: > 0 } values && values.All(v => IsSanitized(v, depth + 1)),
            "template_string" => value.NamedChildren.Where(c => c.Kind == "template_substitution")
                .SelectMany(c => c.NamedChildren)
                .All(part => StringFlow.IsConstant(part) || IsSanitized(part, depth + 1)),
            "binary_expression" when StringFlow.Operator(value) == "+" && value.Field("left") is { } left && value.Field("right") is { } right =>
                (StringFlow.IsConstant(left) || IsSanitized(left, depth + 1)) && (StringFlow.IsConstant(right) || IsSanitized(right, depth + 1)),
            _ => false,
        };
    }

    /// <summary>Sanitizers, escapers and Trusted Types policies (<c>policy.createHTML</c>, <c>trustedHTMLFromString</c>).</summary>
    private static bool SaysSafe(string callee) =>
        callee.Contains("sanitize", StringComparison.OrdinalIgnoreCase) || callee.Contains("escape", StringComparison.OrdinalIgnoreCase)
        || callee.Contains("purify", StringComparison.OrdinalIgnoreCase) || callee.Contains("createHTML", StringComparison.Ordinal)
        || callee.Contains("trusted", StringComparison.OrdinalIgnoreCase);
}
