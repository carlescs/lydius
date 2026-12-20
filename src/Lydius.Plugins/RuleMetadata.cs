using System.Collections.ObjectModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Lydius.Core.Findings;

namespace Lydius.Plugins;

/// <summary>Plugin attributes read from an assembly.</summary>
public sealed record PluginMetadata(string Id, string Name, string Description, int ApiVersion, string? Version);

/// <summary>
/// Reads <see cref="LydiusPluginAttribute"/>, <see cref="LydiusRuleAttribute"/> and <see cref="RuleParameterAttribute"/> as
/// attribute data, so the same code works on loaded types and on types of a <see cref="MetadataLoadContext"/>, whose code
/// never runs (attribute types are matched by name, as they belong to another context there).
/// </summary>
public static class RuleMetadata
{
    private static readonly ConditionalWeakTable<Type, RuleDefinition> Cache = [];

    /// <summary>The definition of a rule type (cached).</summary>
    /// <exception cref="InvalidOperationException">The type has no <see cref="LydiusRuleAttribute"/>.</exception>
    public static RuleDefinition Of(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return Cache.GetValue(type, t =>
            Read(t, ReadPlugin(t.Assembly)) ?? throw new InvalidOperationException($"{t.FullName} has no [{nameof(LydiusRuleAttribute)}]."));
    }

    /// <summary>The definition of a rule.</summary>
    public static RuleDefinition Of(object rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        return Of(rule.GetType());
    }

    /// <summary>The rule's definition, or null when the type is not a rule.</summary>
    public static RuleDefinition? Read(Type type, PluginMetadata? plugin)
    {
        ArgumentNullException.ThrowIfNull(type);
        var data = type.GetCustomAttributesData();
        var rule = data.FirstOrDefault(a => Is<LydiusRuleAttribute>(a));
        if (rule is null)
        {
            return null;
        }

        var args = rule.ConstructorArguments;
        var helpUri = Named<string>(rule, nameof(LydiusRuleAttribute.HelpUri));
        return new RuleDefinition(
            (string)args[0].Value!,
            (FindingKind)Convert.ToInt32(args[1].Value, System.Globalization.CultureInfo.InvariantCulture),
            (string)args[2].Value!,
            (string)args[4].Value!,
            (Severity)Convert.ToInt32(args[3].Value, System.Globalization.CultureInfo.InvariantCulture),
            helpUri is null ? null : new Uri(helpUri, UriKind.Absolute))
        {
            PluginId = plugin?.Id,
            PluginName = plugin?.Name,
            Group = Named<string>(rule, nameof(LydiusRuleAttribute.Group)) is { } group && !string.IsNullOrWhiteSpace(group) ? group.Trim() : null,
            Parameters = [.. data.Where(a => Is<RuleParameterAttribute>(a)).Select(ReadParameter)],
            EnabledByDefault = NamedValue(rule, nameof(LydiusRuleAttribute.EnabledByDefault)) is not false,
            IsSecurityHotspot = NamedValue(rule, nameof(LydiusRuleAttribute.IsSecurityHotspot)) is true,
            IsCodeSmell = NamedValue(rule, nameof(LydiusRuleAttribute.IsCodeSmell)) is true,
        };
    }

    /// <summary>The assembly's plugin attribute, or null when it is not a plugin.</summary>
    public static PluginMetadata? ReadPlugin(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var data = assembly.GetCustomAttributesData();
        if (data.FirstOrDefault(a => Is<LydiusPluginAttribute>(a)) is not { } plugin)
        {
            return null;
        }

        var version = data.FirstOrDefault(a => a.AttributeType.FullName == typeof(AssemblyInformationalVersionAttribute).FullName)
            ?.ConstructorArguments[0].Value as string;
        return new PluginMetadata(
            (string)plugin.ConstructorArguments[0].Value!,
            (string)plugin.ConstructorArguments[1].Value!,
            (string)plugin.ConstructorArguments[2].Value!,
            NamedValue(plugin, nameof(LydiusPluginAttribute.ApiVersion)) is { } api
                ? Convert.ToInt32(api, System.Globalization.CultureInfo.InvariantCulture)
                : LydiusPluginAttribute.CurrentApiVersion,
            version ?? assembly.GetName().Version?.ToString());
    }

    private static RuleParameterDefinition ReadParameter(CustomAttributeData attribute)
    {
        var args = attribute.ConstructorArguments;
        var options = NamedValue(attribute, nameof(RuleParameterAttribute.Options)) is ReadOnlyCollection<CustomAttributeTypedArgument> items
            ? items.Select(i => (string)i.Value!).ToList()
            : null;
        return new RuleParameterDefinition(
            (string)args[0].Value!,
            (RuleParameterType)Convert.ToInt32(args[1].Value, System.Globalization.CultureInfo.InvariantCulture),
            (string)args[2].Value!,
            (string)args[3].Value!,
            NamedValue(attribute, nameof(RuleParameterAttribute.Default)) is { } value ? JsonSerializer.SerializeToElement(value) : null,
            NamedValue(attribute, nameof(RuleParameterAttribute.Minimum)) as double?,
            NamedValue(attribute, nameof(RuleParameterAttribute.Maximum)) as double?,
            options);
    }

    private static bool Is<T>(CustomAttributeData data) where T : Attribute =>
        data.AttributeType.FullName == typeof(T).FullName;

    private static object? NamedValue(CustomAttributeData data, string name)
    {
        foreach (var argument in data.NamedArguments)
        {
            if (argument.MemberName == name)
            {
                return argument.TypedValue.Value;
            }
        }

        return null;
    }

    private static T? Named<T>(CustomAttributeData data, string name) where T : class => NamedValue(data, name) as T;
}
