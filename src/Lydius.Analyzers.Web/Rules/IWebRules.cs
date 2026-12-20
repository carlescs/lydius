using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Analyzers.Web.Rules;

/// <summary>
/// One HTML check, shipped in a plugin (ADR 0040, ADR 0047). Rules see one file at a time, as a tree-sitter syntax tree;
/// <see cref="WebSyntaxTree.Elements"/> gives its elements with their attributes. A rule class carries a
/// <see cref="LydiusRuleAttribute"/> with kind <see cref="FindingKind.Sast"/>, which gives its id, severity and help
/// link; it has a parameterless constructor, or one taking <see cref="RuleParameters"/> when it declares
/// <see cref="RuleParameterAttribute"/>s.
/// </summary>
public interface IHtmlRule
{
    /// <summary>Stable id, part of the fingerprint: never rename one.</summary>
    string Id => RuleMetadata.Of(GetType()).Id;

    Severity Severity => RuleMetadata.Of(GetType()).Severity ?? Severity.Medium;

    /// <summary>Usually the CWE entry, or the WCAG criterion.</summary>
    Uri? HelpUri => RuleMetadata.Of(GetType()).HelpUri;

    bool IsSecurityHotspot => RuleMetadata.Of(GetType()).IsSecurityHotspot;

    bool IsCodeSmell => RuleMetadata.Of(GetType()).IsCodeSmell;

    IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct);
}

/// <summary>
/// One CSS check, shipped in a plugin (ADR 0040, ADR 0047). It runs on <c>.css</c> files and on the CSS of every HTML
/// <c>&lt;style&gt;</c> element; node lines are the file's either way. Otherwise as <see cref="IHtmlRule"/>.
/// </summary>
public interface ICssRule
{
    /// <summary>Stable id, part of the fingerprint: never rename one.</summary>
    string Id => RuleMetadata.Of(GetType()).Id;

    Severity Severity => RuleMetadata.Of(GetType()).Severity ?? Severity.Medium;

    /// <summary>Usually the CWE entry, or the specification.</summary>
    Uri? HelpUri => RuleMetadata.Of(GetType()).HelpUri;

    bool IsSecurityHotspot => RuleMetadata.Of(GetType()).IsSecurityHotspot;

    bool IsCodeSmell => RuleMetadata.Of(GetType()).IsCodeSmell;

    IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct);
}

/// <summary>
/// A problem at <paramref name="Node"/>. The node's text is part of the fingerprint, so pick the smallest node that
/// identifies the problem (the start tag, the declaration), not the whole element or rule.
/// </summary>
/// <param name="Severity">Overrides the rule's severity for this match.</param>
public sealed record WebRuleMatch(WebNode Node, string Message, Severity? Severity = null);
