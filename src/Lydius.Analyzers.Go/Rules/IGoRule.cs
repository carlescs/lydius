using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Analyzers.Go.Rules;

/// <summary>
/// One Go check, shipped in a plugin (ADR 0040, ADR 0088). Rules see one file at a time, as a tree-sitter syntax
/// tree: there are no types and no module cache, so a rule finds what a name refers to through
/// <see cref="GoSyntaxTree.Resolve"/> (the file's imports) and the code around it. A rule class carries a
/// <see cref="LydiusRuleAttribute"/> with kind <see cref="FindingKind.Sast"/>, which gives its id, severity and help
/// link; it has a parameterless constructor, or one taking <see cref="RuleParameters"/> when it declares
/// <see cref="RuleParameterAttribute"/>s.
/// </summary>
public interface IGoRule
{
    /// <summary>Stable id, part of the fingerprint: never rename one.</summary>
    string Id => RuleMetadata.Of(GetType()).Id;

    Severity Severity => RuleMetadata.Of(GetType()).Severity ?? Severity.Medium;

    /// <summary>Usually the CWE entry.</summary>
    Uri? HelpUri => RuleMetadata.Of(GetType()).HelpUri;

    bool IsSecurityHotspot => RuleMetadata.Of(GetType()).IsSecurityHotspot;

    bool IsCodeSmell => RuleMetadata.Of(GetType()).IsCodeSmell;

    /// <summary>
    /// Whether test files (<c>*_test.go</c>) are analyzed too. False for security rules and rules about sizes: tests
    /// use fixed passwords and self-signed certificates on purpose, and are long.
    /// </summary>
    bool IncludesTests => true;

    IEnumerable<GoRuleMatch> Analyze(GoSyntaxTree tree, CancellationToken ct);
}

/// <summary>
/// A problem at <paramref name="Node"/>. The node's text is part of the fingerprint, so pick the smallest node that
/// identifies the problem (the call, the assignment), not the whole statement.
/// </summary>
/// <param name="Severity">Overrides the rule's severity for this match.</param>
/// <param name="SnippetNode">When set, the snippet covers this node instead of only a few lines around <paramref name="Node"/>.</param>
public sealed record GoRuleMatch(GoNode Node, string Message, Severity? Severity = null, GoNode? SnippetNode = null);
