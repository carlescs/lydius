using Lydius.Core.Findings;
using Microsoft.CodeAnalysis;

namespace Lydius.Analyzers.CSharp.Rules;

/// <summary>One C# check. Rules see one syntax tree at a time, with its semantic model.</summary>
public interface ICSharpRule
{
    /// <summary>Stable id, part of the fingerprint: never rename one.</summary>
    string Id { get; }

    Severity Severity { get; }

    /// <summary>Usually the CWE entry.</summary>
    Uri HelpUri { get; }

    IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct);
}

/// <summary>
/// A problem at <paramref name="Node"/>. The node's text is part of the fingerprint, so pick the
/// smallest node that identifies the problem (the call, the assignment), not the whole statement.
/// </summary>
/// <param name="Severity">Overrides the rule's severity for this match.</param>
/// <param name="SnippetNode">When set, the snippet covers this node instead of only a few lines around <paramref name="Node"/>.</param>
/// <param name="Complexity">For cyclomatic complexity findings, how the score was calculated.</param>
public sealed record RuleMatch(
    SyntaxNode Node,
    string Message,
    Severity? Severity = null,
    SyntaxNode? SnippetNode = null,
    ComplexityBreakdown? Complexity = null);
