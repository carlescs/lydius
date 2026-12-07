namespace Lydius.Data.Entities;

/// <summary>Content-addressed text/JSON blob (snippets, dependency paths, complexity breakdowns) shared across analyses.</summary>
public sealed class ContentBlob
{
    /// <summary>Lowercase SHA-256 hex digest of <see cref="Content"/>.</summary>
    public required string Hash { get; set; }

    public required string Content { get; set; }
}
