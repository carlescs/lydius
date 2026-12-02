using System.Text.Json.Serialization;

namespace Lydius.Core.Findings;

/// <summary>The family of analyzer that produced a finding.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FindingKind>))]
public enum FindingKind
{
    Sast,
    Sca,
    Secret,
}
