using System.Text.Json.Serialization;

namespace Lydius.Core.Findings;

/// <summary>Severity of a finding, ordered from least to most severe.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Severity>))]
public enum Severity
{
    Info = 0,
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4,
}
