using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Core.Rules;

namespace Lydius.Api.Analyses;

/// <summary>
/// What a project's analyses cover: findings of rules it left on (ADR 0020) in paths it did not exclude (ADR 0060).
/// Findings outside it count neither way: an upload's are dropped (an older CLI may still send them), a baseline's are not
/// "fixed", and their open issues stay as they are, so taking a rule or a path back in does not report them as new.
/// </summary>
internal sealed class AnalysisScope(IReadOnlyCollection<string> disabledRules, IEnumerable<string> analysisExclusions)
{
    private readonly HashSet<string> disabled = disabledRules.ToHashSet(StringComparer.Ordinal);

    public PathExclusions ExcludedPaths { get; } = new(analysisExclusions);

    /// <summary>True when every finding is in scope.</summary>
    public bool IsEverything => disabled.Count == 0 && ExcludedPaths.IsEmpty;

    public bool Includes(FindingKind kind, string ruleId, string filePath) =>
        RuleCatalog.IsEnabled(kind, ruleId, disabled) && !ExcludedPaths.IsExcluded(filePath);
}
