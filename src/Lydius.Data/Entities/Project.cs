namespace Lydius.Data.Entities;

/// <summary>One per repository.</summary>
public sealed class Project
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public string? RepoUrl { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
