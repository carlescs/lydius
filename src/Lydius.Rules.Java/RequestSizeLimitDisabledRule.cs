using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>setMaxUploadSize(-1)</c>, <c>setMaxFileSize(DataSize.ofBytes(-1))</c> and <c>@MultipartConfig</c> without
/// <c>maxFileSize</c>.
/// </summary>
[LydiusRule(
    "java/request-size-limit-disabled",
    FindingKind.Sast,
    "Upload without a size limit",
    Severity.Medium,
    "setMaxUploadSize(-1), setMaxFileSize(DataSize.ofBytes(-1)) and @MultipartConfig without maxFileSize.",
    HelpUri = "https://cwe.mitre.org/data/definitions/770.html",
    Group = "Denial of service",
    IsSecurityHotspot = true)]
public sealed class RequestSizeLimitDisabledRule() : JavaNodeRule("method_invocation", "marker_annotation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "marker_annotation")
        {
            return J.AnnotationName(node) == "MultipartConfig" ? At(node, "Anyone can fill the disk (CWE-770). Set maxFileSize and maxRequestSize.") : null;
        }

        return J.Name(node) is "setMaxUploadSize" or "setMaxUploadSizePerFile" or "setMaxFileSize" or "setMaxRequestSize" or "setSizeMax" or "setFileSizeMax" && J.Arg(node, 0) is { } size && (J.Integer(size) == -1 || J.Name(size) is "ofBytes" && J.Integer(J.Arg(size, 0)) == -1) ? At(node, "Anyone can fill the disk or memory (CWE-770). Set a limit.") : null;
    }
}
