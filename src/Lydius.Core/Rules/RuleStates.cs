using System.Text.Json.Serialization;

namespace Lydius.Core.Rules;

/// <summary>Whether a rule runs (ADR 0069).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RuleState>))]
public enum RuleState
{
    Enabled,
    Disabled,
}

/// <summary>
/// Rules turned on or off: rule id → state (ADR 0069). The server keeps one map for every project and one per project,
/// which wins over it; a rule in neither runs as its plugin says (<c>EnabledByDefault</c>). The server-wide map stores only
/// the states that differ from the rule's own; a project's may repeat them, which pins them against a server-wide change.
/// </summary>
public sealed class RuleStates : Dictionary<string, RuleState>
{
    public RuleStates()
        : base(StringComparer.Ordinal)
    {
    }

    public RuleStates(IDictionary<string, RuleState> values)
        : base(values, StringComparer.Ordinal)
    {
    }
}
