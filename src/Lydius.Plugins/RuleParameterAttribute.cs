using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Lydius.Plugins;

/// <summary>The kind of value a rule parameter takes; the dashboard builds its form control from it.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RuleParameterType>))]
[SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "They name the kind of value, as JSON Schema does.")]
public enum RuleParameterType
{
    Integer,
    Number,
    Boolean,
    String,

    /// <summary>One of <see cref="RuleParameterAttribute.Options"/>.</summary>
    Choice,
}

/// <summary>
/// A setting of a rule that each project may change on its Rules tab. The rule reads it from the
/// <see cref="RuleParameters"/> given to its constructor.
/// </summary>
/// <param name="name">Key of the value, e.g. <c>max</c>; stable, like rule ids.</param>
/// <param name="type">Kind of value.</param>
/// <param name="label">Short label for the form.</param>
/// <param name="description">What it changes.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class RuleParameterAttribute(string name, RuleParameterType type, string label, string description) : Attribute
{
    public string Name { get; } = name;

    public RuleParameterType Type { get; } = type;

    public string Label { get; } = label;

    public string Description { get; } = description;

    /// <summary>The value of a project that never set one: an <c>int</c>, <c>double</c>, <c>bool</c> or <c>string</c> matching <see cref="Type"/>.</summary>
    public object? Default { get; init; }

    /// <summary>Lowest value of a numeric parameter (unset: none).</summary>
    public double Minimum { get; init; }

    /// <summary>Highest value of a numeric parameter (unset: none).</summary>
    public double Maximum { get; init; }

    /// <summary>The values a <see cref="RuleParameterType.Choice"/> parameter accepts.</summary>
    [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "Attribute arguments are arrays.")]
    public string[]? Options { get; init; }
}
