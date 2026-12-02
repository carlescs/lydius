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

    public List<Branch> Branches { get; set; } = [];
}
