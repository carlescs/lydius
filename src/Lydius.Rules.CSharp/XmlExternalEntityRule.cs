using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// XML parsers set up to resolve external entities: an <c>XmlUrlResolver</c> (or <c>XmlSecureResolver</c>)
/// assigned to <c>XmlResolver</c> on <c>XmlDocument</c>, <c>XmlReaderSettings</c> or <c>XmlTextReader</c> (High); <c>DtdProcessing = DtdProcessing.Parse</c> and
/// <c>ProhibitDtd = false</c>, which allow entity expansion (Medium).
/// </summary>
[LydiusRule(
    "csharp/xxe",
    FindingKind.Sast,
    "XML external entities",
    Severity.High,
    "XML parsers given an XmlUrlResolver, and DTD processing turned on (Medium).",
    HelpUri = "https://cwe.mitre.org/data/definitions/611.html",
    Group = "Injection")]
public sealed class XmlExternalEntityRule : ICSharpRule
{
    private const string Xml = "System.Xml.";

    private static readonly string[] ResolverOwners = [Xml + "XmlDocument", Xml + "XmlReaderSettings", Xml + "XmlTextReader"];

    private static readonly string[] Resolvers = [Xml + "XmlUrlResolver", Xml + "XmlSecureResolver"];

    private static readonly string[] DtdOwners = [Xml + "XmlReaderSettings", Xml + "XmlTextReader"];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            if (MemberAssignment.Of(node, model, ct) is not { } assignment)
            {
                continue;
            }

            switch (assignment.Name)
            {
                case "XmlResolver" when IsOwnedBy(assignment, ResolverOwners) && CreatesResolver(assignment.Value, model, ct) is { } resolver:
                    yield return new RuleMatch(
                        node,
                        $"An {resolver} lets the XML document load external entities: local files and URLs of the attacker's choice (XXE, CWE-611). Leave XmlResolver null.");
                    break;

                case "DtdProcessing" when IsOwnedBy(assignment, DtdOwners)
                    && MemberAssignment.IsEnumMember(assignment.Value, Xml + "DtdProcessing", "Parse", model, ct):
                case "ProhibitDtd" when IsOwnedBy(assignment, DtdOwners) && MemberAssignment.IsFalse(assignment.Value, model, ct):
                    yield return new RuleMatch(
                        node,
                        "DTD processing is on: untrusted XML can expand entities without bound and, with a resolver, read external entities (CWE-611, CWE-776). Use DtdProcessing.Prohibit or Ignore.",
                        Severity.Medium);
                    break;
            }
        }
    }

    /// <summary>Resolved owners must be one of <paramref name="owners"/>; unresolved ones (no type known) are accepted on the member's distinctive name.</summary>
    private static bool IsOwnedBy(MemberAssignment assignment, string[] owners) =>
        assignment.OwnerTypes.Count == 0 || assignment.OwnerTypes.Any(t => t.IsAny(owners));

    private static string? CreatesResolver(ExpressionSyntax value, SemanticModel model, CancellationToken ct) =>
        value is BaseObjectCreationExpressionSyntax creation
        && TypeRef.From(model.GetTypeInfo(creation, ct).Type) is { } type && type.IsAny(Resolvers)
            ? type.Name
            : null;
}
