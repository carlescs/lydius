using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>SignedXml.CheckSignature()</c> without a key or certificate: it trusts the key inside the document, so anyone
/// can sign it again.
/// </summary>
[LydiusRule(
    "csharp/xml-signature-key",
    FindingKind.Sast,
    "XML signature checked with its own key",
    Severity.High,
    "SignedXml.CheckSignature() without a key or certificate: it trusts the key inside the document, so anyone can sign it again.",
    HelpUri = "https://cwe.mitre.org/data/definitions/347.html",
    Group = "Cryptography")]
public sealed class XmlSignatureKeyRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.ArgumentList.Arguments.Count == 0 && CallTarget.Of(node, model, ct) is { Name: "CheckSignature" } call
            && (call.ContainingType?.Is("System.Security.Cryptography.Xml.SignedXml") == true || call.ReceiverTypes.Any(t => t.Is("System.Security.Cryptography.Xml.SignedXml")))
            ? At(node, "This accepts any document signed with the key it carries. Pass the key or certificate you trust to CheckSignature.")
            : null;
}
