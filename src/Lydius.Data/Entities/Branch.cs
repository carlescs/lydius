namespace Lydius.Data.Entities;

public sealed class Branch
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Project? Project { get; set; }

    public required string Name { get; set; }

    public bool IsMain { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
