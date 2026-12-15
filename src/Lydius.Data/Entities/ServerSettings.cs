using Lydius.Core.Contracts;
using Lydius.Core.Rules;

namespace Lydius.Data.Entities;

/// <summary>
/// Settings admins change in the dashboard (Settings → Server), as opposed to the configuration read at startup. At
/// most one row: <see cref="Id"/> is always 1, and a missing row means every default.
/// </summary>
public sealed class ServerSettings
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    /// <summary>Whether <c>/mcp</c> answers and users may make personal access tokens (ADR 0031). Off by default.</summary>
    public bool McpEnabled { get; set; }

    /// <summary>
    /// Whether people may sign in with passkeys and add new ones (ADR 0054). On by default; when off, existing passkeys
    /// stay stored (users can still list and remove them) but no longer sign anyone in.
    /// </summary>
    public bool PasskeysEnabled { get; set; } = true;

    /// <summary>
    /// Default number of days a branch or merge request stays visible in a project's default list
    /// (<c>0</c> means show all). Projects may override this individually.
    /// </summary>
    public int ActiveBranchWindowDays { get; set; } = BranchWindowLimits.DefaultDays;

    /// <summary>
    /// Number of days historical analyses are kept before background cleanup deletes them
    /// (<c>0</c> means keep forever). The latest analysis of every branch is always kept.
    /// </summary>
    public int AnalysisRetentionDays { get; set; } = RetentionLimits.DefaultDays;

    /// <summary>
    /// Rules that remove branches with no analysis for some days, by branch name pattern; the first matching rule
    /// applies, and a project's main branch is never removed (ADR 0061). Empty by default: no branch is removed.
    /// Projects may override them.
    /// </summary>
    public List<BranchRetentionRule> BranchRetentionRules { get; set; } = [];

    /// <summary>
    /// Default quality gate policy for all projects. Projects may override this individually.
    /// </summary>
    public QualityGatePolicy QualityGate { get; set; } = QualityGatePolicy.Default;

    /// <summary>
    /// Severities every project gives rules in place of their own, by rule id, unless the project overrides them too
    /// (ADR 0048). Values equal to a rule's own severity are not stored.
    /// </summary>
    public SeverityOverrides SeverityOverrides { get; set; } = [];

    /// <summary>
    /// Rules turned on or off for every project, by rule id, unless the project chooses too (ADR 0069). States equal to a
    /// rule's own default are not stored.
    /// </summary>
    public RuleStates RuleStates { get; set; } = [];
}
