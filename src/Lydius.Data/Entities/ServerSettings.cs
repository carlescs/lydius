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
}
