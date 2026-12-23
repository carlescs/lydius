using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Access-Control-Allow-Origin: *</c>, <c>@CrossOrigin</c> without origins or with <c>*</c>,
/// <c>allowedOrigins("*")</c> and <c>addAllowedOrigin("*")</c>.
/// </summary>
[LydiusRule(
    "java/permissive-cors",
    FindingKind.Sast,
    "CORS open to every site",
    Severity.Medium,
    "Access-Control-Allow-Origin: *, @CrossOrigin without origins or with *, allowedOrigins(\"*\") and addAllowedOrigin(\"*\").",
    HelpUri = "https://cwe.mitre.org/data/definitions/942.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class PermissiveCorsRule() : JavaNodeRule("method_invocation", "annotation", "marker_annotation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind != "method_invocation")
        {
            return J.AnnotationName(node) == "CrossOrigin" && (node.Kind == "marker_annotation" || Origins(node) is { } origins && origins.Contains("\"*\"", StringComparison.Ordinal)) ? At(node, "Every site can read the answers (CWE-942). Name the sites that may.") : null;
        }

        return J.Name(node) is "setHeader" or "addHeader" && J.Args(node) is [{ } name, { } value] && string.Equals(J.Text(name), "Access-Control-Allow-Origin", StringComparison.OrdinalIgnoreCase) && J.Text(value) == "*" || J.Name(node) is "allowedOrigins" or "addAllowedOrigin" or "allowedOriginPatterns" or "addAllowedOriginPattern" && J.Args(node).Any(a => J.Text(a) == "*") ? At(node, "Every site can read the answers (CWE-942). Name the sites that may.") : null;
    }

    private static string? Origins(JavaNode annotation) => (J.Element(annotation, "origins") ?? J.Element(annotation, "value"))?.Text;
}
