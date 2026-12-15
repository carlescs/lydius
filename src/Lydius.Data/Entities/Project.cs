using Lydius.Core.Contracts;
using Lydius.Core.Rules;

namespace Lydius.Data.Entities;

/// <summary>One per repository.</summary>
public sealed class Project
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public string? RepoUrl { get; set; }

    /// <summary>Branch whose analyses are the baseline for new branches.</summary>
    public string MainBranch { get; set; } = "main";

    /// <summary>SHA-256 (hex) of the project's CI token. The token itself is shown once and never stored.</summary>
    public required string TokenHash { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// The rules this project turned on or off, by catalog id (<see cref="RuleCatalog"/>); a rule left out inherits the
    /// server-wide state, else its plugin's default (ADR 0069). Read through <c>RuleSelection</c>, never on its own.
    /// </summary>
    public RuleStates RuleStates { get; set; } = [];

    /// <summary>
    /// Glob patterns of paths left out of the analysis (ADR 0060): the CLI does not scan them, and the server drops
    /// findings in them and leaves their issues as they are. Matched as <see cref="Lydius.Core.Analysis.PathExclusions"/> does.
    /// </summary>
    public List<string> AnalysisExclusions { get; set; } = [];

    /// <summary>Glob patterns of paths left out of code coverage only, overall and on new code (ADR 0060).</summary>
    public List<string> CoverageExclusions { get; set; } = [];

    /// <summary>The project's values for rule parameters, checked against the plugins' parameter definitions when set (ADR 0040).</summary>
    public RuleSettings RuleSettings { get; set; } = [];

    /// <summary>
    /// Severities the project gives rules in place of their own, by rule id (ADR 0048). They win over the server-wide
    /// overrides; a rule left out inherits the server's override, or else keeps its plugin's severity.
    /// </summary>
    public SeverityOverrides SeverityOverrides { get; set; } = [];

    /// <summary>
    /// Optional per-project override for how many days a branch or merge request stays visible in the default list
    /// (<c>null</c> inherits the global server setting; <c>0</c> shows all).
    /// </summary>
    public int? ActiveBranchWindowDays { get; set; }

    /// <summary>
    /// Optional per-project quality gate policy override (<c>null</c> inherits the global server setting).
    /// </summary>
    public QualityGatePolicy? QualityGate { get; set; }

    /// <summary>
    /// Optional per-project branch removal rules (ADR 0061); <c>null</c> inherits the server's rules, an empty list
    /// removes no branch of this project.
    /// </summary>
    public List<BranchRetentionRule>? BranchRetentionRules { get; set; }

    public List<Branch> Branches { get; set; } = [];
}
