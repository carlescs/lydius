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

    /// <summary>Catalog ids of the rules turned off for this project (<c>RuleCatalog</c>); every other rule is on, new ones included.</summary>
    public List<string> DisabledRules { get; set; } = [];

    /// <summary>The highest cyclomatic complexity a method may have before <c>csharp/cyclomatic-complexity</c> reports it (<see cref="ComplexityLimits"/>).</summary>
    public int MaxCyclomaticComplexity { get; set; } = ComplexityLimits.Default;

    /// <summary>
    /// Optional per-project override for how many days a branch or merge request stays visible in the default list
    /// (<c>null</c> inherits the global server setting; <c>0</c> shows all).
    /// </summary>
    public int? ActiveBranchWindowDays { get; set; }

    public List<Branch> Branches { get; set; } = [];
}
