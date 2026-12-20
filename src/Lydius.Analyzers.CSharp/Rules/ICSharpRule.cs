using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;

namespace Lydius.Analyzers.CSharp.Rules;

/// <summary>
/// One C# check, shipped in a plugin (ADR 0040). Rules see one syntax tree at a time, with its semantic model. A rule class
/// carries a <see cref="LydiusRuleAttribute"/> with kind <see cref="FindingKind.Sast"/>, which gives its id, severity and help
/// link; it has a parameterless constructor, or one taking <see cref="RuleParameters"/> when it declares
/// <see cref="RuleParameterAttribute"/>s.
/// </summary>
public interface ICSharpRule
{
    /// <summary>Stable id, part of the fingerprint: never rename one.</summary>
    string Id => RuleMetadata.Of(GetType()).Id;

    Severity Severity => RuleMetadata.Of(GetType()).Severity ?? Severity.Medium;

    /// <summary>Usually the CWE entry.</summary>
    Uri? HelpUri => RuleMetadata.Of(GetType()).HelpUri;

    bool IsSecurityHotspot => RuleMetadata.Of(GetType()).IsSecurityHotspot;

    bool IsCodeSmell => RuleMetadata.Of(GetType()).IsCodeSmell;

    IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct);
}

/// <summary>
/// A problem at <paramref name="Node"/>. The node's text is part of the fingerprint, so pick the
/// smallest node that identifies the problem (the call, the assignment), not the whole statement.
/// </summary>
/// <param name="Severity">Overrides the rule's severity for this match.</param>
/// <param name="SnippetNode">When set, the snippet covers this node instead of only a few lines around <paramref name="Node"/>.</param>
/// <param name="Complexity">For complexity findings, how the score was calculated.</param>
/// <param name="Span">
/// When set, the finding's lines and the text in its fingerprint come from this span (a comment, a type's name) instead of
/// <paramref name="Node"/>, which still gives the enclosing member.
/// </param>
public sealed record RuleMatch(
    SyntaxNode Node,
    string Message,
    Severity? Severity = null,
    SyntaxNode? SnippetNode = null,
    ComplexityBreakdown? Complexity = null,
    Microsoft.CodeAnalysis.Text.TextSpan? Span = null);
