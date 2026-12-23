namespace Lydius.Data.Entities;

/// <summary>A person who signs in to the dashboard. The first one is created by the setup assistant.</summary>
public sealed class User
{
    public Guid Id { get; set; }

    /// <summary>Sign-in name as entered; unique ignoring case (see <see cref="NormalizedUserName"/>).</summary>
    public required string UserName { get; set; }

    /// <summary>Lower-case <see cref="UserName"/>, for case-insensitive uniqueness and lookups.</summary>
    public required string NormalizedUserName { get; set; }

    public string? DisplayName { get; set; }

    /// <summary>PBKDF2 hash in ASP.NET Core Identity's format; never the password itself.</summary>
    public required string PasswordHash { get; set; }

    /// <summary>Changes when the password changes, so sessions signed in with the old one stop working.</summary>
    public required string SecurityStamp { get; set; }

    public bool IsAdmin { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? LastSignInAt { get; set; }

    /// <summary>The dashboard's colour theme for this user: <c>system</c> (follow the device), <c>light</c> or <c>dark</c>.</summary>
    public string Theme { get; set; } = UserThemes.System;

    /// <summary>Push a notification to the user's devices when the quality gate fails on a project's main branch (ADR 0028).</summary>
    public bool NotifyMainGateFailed { get; set; } = true;

    /// <summary>Push a notification when the quality gate fails on a merge request.</summary>
    public bool NotifyMergeRequestGateFailed { get; set; }

    /// <summary>
    /// Projects this user hid from the overview's "open issues by project" chart. A list of hidden ones, so projects
    /// added later show until the user hides them.
    /// </summary>
    public List<Guid> HiddenOverviewProjectIds { get; set; } = [];

    /// <summary>Where the user put the overview's panels (ADR 0080); null for the default layout.</summary>
    public List<OverviewPanel>? OverviewLayout { get; set; }
}

/// <summary>The values of <see cref="User.Theme"/>.</summary>
public static class UserThemes
{
    public const string System = "system";
    public const string Light = "light";
    public const string Dark = "dark";

    public static readonly IReadOnlyList<string> All = [System, Light, Dark];
}
