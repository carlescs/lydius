namespace Lydius.Core.Contracts;

/// <summary>
/// Removes a branch whose name matches <see cref="Pattern"/> once it has had no analysis for <see cref="Days"/> days
/// (ADR 0061). <c>0</c> days keeps matching branches, so a rule can exempt them from later, broader ones.
/// </summary>
/// <param name="Pattern">
/// A branch name pattern: <c>*</c> matches any run of characters (<c>/</c> included) and <c>?</c> one character; the
/// rest matches literally and case-sensitively. <c>claude/*</c> matches <c>claude/fix-x</c>, <c>qa</c> only <c>qa</c>.
/// </param>
/// <param name="Days">Days without an analysis before the branch is removed; <c>0</c> keeps it.</param>
public sealed record BranchRetentionRule(string Pattern, int Days);

/// <summary>Limits, matching and validation of <see cref="BranchRetentionRule"/> lists (ADR 0061).</summary>
public static class BranchRetention
{
    public const int MaxRules = 50;
    public const int MaxPatternLength = 255;
    public const int MinimumDays = 0;
    public const int MaximumDays = 3650;

    /// <summary>The first rule whose pattern matches <paramref name="branch"/>, or null when none does: rules are tried in order.</summary>
    public static BranchRetentionRule? FirstMatch(IEnumerable<BranchRetentionRule> rules, string branch) =>
        rules.FirstOrDefault(rule => Matches(rule.Pattern, branch));

    /// <summary>Whether <paramref name="branch"/> matches the glob <paramref name="pattern"/> (<c>*</c> any run, <c>?</c> one character).</summary>
    public static bool Matches(string pattern, string branch)
    {
        // Iterative wildcard matching with backtracking to the last '*': linear in practice, no regex.
        int p = 0, b = 0, star = -1, resume = 0;
        while (b < branch.Length)
        {
            if (p < pattern.Length && (pattern[p] == '?' || pattern[p] == branch[b]))
            {
                p++;
                b++;
            }
            else if (p < pattern.Length && pattern[p] == '*')
            {
                star = p++;
                resume = b;
            }
            else if (star >= 0)
            {
                p = star + 1;
                b = ++resume;
            }
            else
            {
                return false;
            }
        }

        while (p < pattern.Length && pattern[p] == '*')
        {
            p++;
        }

        return p == pattern.Length;
    }

    /// <summary>Errors keyed for a validation problem (<paramref name="field"/>), or null when the rules are valid.</summary>
    public static Dictionary<string, string[]>? Validate(IReadOnlyList<BranchRetentionRule> rules, string field)
    {
        var errors = new List<string>();
        if (rules.Count > MaxRules)
        {
            errors.Add($"At most {MaxRules} rules.");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < rules.Count; i++)
        {
            var rule = rules[i];
            var pattern = rule?.Pattern?.Trim() ?? "";
            if (pattern.Length is 0 or > MaxPatternLength)
            {
                errors.Add($"Rule {i + 1}: a pattern of 1 to {MaxPatternLength} characters is required.");
            }
            else if (!seen.Add(pattern))
            {
                errors.Add($"Rule {i + 1}: the pattern '{pattern}' is already used by an earlier rule.");
            }

            if (rule is null || rule.Days is < MinimumDays or > MaximumDays)
            {
                errors.Add($"Rule {i + 1}: days must be between {MinimumDays} and {MaximumDays} (0 keeps matching branches).");
            }
        }

        return errors.Count == 0 ? null : new Dictionary<string, string[]> { [field] = [.. errors] };
    }

    /// <summary>The rules as stored: patterns trimmed, order kept.</summary>
    public static List<BranchRetentionRule> Normalize(IEnumerable<BranchRetentionRule> rules) =>
        [.. rules.Select(rule => rule with { Pattern = rule.Pattern.Trim() })];
}
