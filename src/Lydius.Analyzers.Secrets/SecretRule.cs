using System.Text.RegularExpressions;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.Secrets;

/// <summary>
/// One kind of secret. <see cref="Pattern"/> captures the secret value in a group named <c>secret</c>
/// (and, for generic rules, the variable name in <c>key</c>; letters, digits, <c>_</c>, <c>.</c> and <c>-</c>
/// right before the group are added to it, so the pattern can start at a keyword).
/// </summary>
/// <param name="Id">Stable rule id, part of the fingerprint: never rename one.</param>
/// <param name="Name">What was found, for messages ("GitHub token").</param>
/// <param name="Keywords">Cheap pre-filter: the pattern runs only on files containing one of these (case-insensitive).</param>
/// <param name="MinEntropy">Minimum Shannon entropy (bits per character) of the value; 0 to skip the check.</param>
/// <param name="IsGeneric">
/// Generic rules (variable names, URL passwords) run after the specific ones and skip values a specific rule already reported.
/// </param>
public sealed record SecretRule(
    string Id,
    string Name,
    Severity Severity,
    Regex Pattern,
    IReadOnlyList<string> Keywords,
    double MinEntropy = 0,
    bool IsGeneric = false);
