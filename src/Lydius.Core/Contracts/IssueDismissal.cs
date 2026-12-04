using System.Text.Json.Serialization;

namespace Lydius.Core.Contracts;

/// <summary>Why an issue is dismissed: it is not a real problem, or it is one the team accepts.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DismissalReason>))]
public enum DismissalReason
{
    FalsePositive,
    WontFix,
}

/// <summary>An issue's dismissal: why, by whom and when.</summary>
/// <param name="By">A user name, or <c>admin key</c>.</param>
public sealed record IssueDismissal(DismissalReason Reason, string? Comment, string By, DateTimeOffset At);
