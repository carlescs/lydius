using System.Text.RegularExpressions;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Analyzers.Secrets;

/// <summary>
/// One kind of secret, shipped in a plugin (ADR 0040) as a class with a <see cref="LydiusRuleAttribute"/> of kind
/// <see cref="FindingKind.Secret"/>, which gives its id, title and severity. <see cref="Pattern"/> captures the secret value
/// in a group named <c>secret</c> (and, for generic rules, the variable name in <c>key</c>; letters, digits, <c>_</c>,
/// <c>.</c> and <c>-</c> right before the group are added to it, so the pattern can start at a keyword).
/// </summary>
public interface ISecretRule
{
    /// <summary>Stable rule id, part of the fingerprint: never rename one.</summary>
    string Id => RuleMetadata.Of(GetType()).Id;

    Severity Severity => RuleMetadata.Of(GetType()).Severity ?? Severity.High;

    /// <summary>What was found, for messages ("GitHub token"); the rule's title unless it says more.</summary>
    string Subject => RuleMetadata.Of(GetType()).Name;

    bool IsSecurityHotspot => RuleMetadata.Of(GetType()).IsSecurityHotspot;

    bool IsCodeSmell => RuleMetadata.Of(GetType()).IsCodeSmell;

    Regex Pattern { get; }

    /// <summary>Cheap pre-filter: the pattern runs only on files containing one of these (case-insensitive).</summary>
    IReadOnlyList<string> Keywords { get; }

    /// <summary>Minimum Shannon entropy (bits per character) of the value; 0 to skip the check.</summary>
    double MinEntropy => 0;

    /// <summary>
    /// Generic rules (variable names, URL passwords) run after the specific ones and skip values a specific rule already reported.
    /// </summary>
    bool IsGeneric => false;

    /// <summary>Values this rule matches that are not secrets (configuration, names), beyond the placeholders every rule skips.</summary>
    bool IsNotSecret(string value) => false;
}

/// <summary>A rule built in code rather than shipped in a plugin, for tests and one-off scans.</summary>
/// <param name="Id">Stable rule id, part of the fingerprint.</param>
/// <param name="Subject">What was found, for messages ("GitHub token").</param>
public sealed record SecretRule(
    string Id,
    string Subject,
    Severity Severity,
    Regex Pattern,
    IReadOnlyList<string> Keywords,
    double MinEntropy = 0,
    bool IsGeneric = false,
    bool IsSecurityHotspot = false,
    bool IsCodeSmell = false) : ISecretRule;
