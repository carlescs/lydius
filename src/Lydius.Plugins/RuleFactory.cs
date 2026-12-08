using System.Reflection;

namespace Lydius.Plugins;

/// <summary>Creates the rules of a plugin assembly.</summary>
public static class RuleFactory
{
    /// <summary>
    /// Creates every rule of type <typeparamref name="T"/> in <paramref name="assembly"/> that <paramref name="include"/> accepts,
    /// in id order. A rule whose constructor takes <see cref="RuleParameters"/> gets them from <paramref name="parameters"/>
    /// (defaults when null); others need a parameterless constructor.
    /// </summary>
    public static IReadOnlyList<T> Create<T>(Assembly assembly, Func<RuleDefinition, RuleParameters>? parameters = null, Func<RuleDefinition, bool>? include = null)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var rules = new List<(string Id, T Rule)>();
        foreach (var type in assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false } && typeof(T).IsAssignableFrom(t)))
        {
            if (type.GetCustomAttribute<LydiusRuleAttribute>() is null)
            {
                continue;
            }

            var definition = RuleMetadata.Of(type);
            if (include?.Invoke(definition) == false)
            {
                continue;
            }

            rules.Add((definition.Id, (T)Create(type, parameters?.Invoke(definition) ?? new RuleParameters(definition.Parameters))));
        }

        return [.. rules.OrderBy(r => r.Id, StringComparer.Ordinal).Select(r => r.Rule)];
    }

    private static object Create(Type type, RuleParameters parameters)
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        if (type.GetConstructor(Flags, [typeof(RuleParameters)]) is { } withParameters)
        {
            return withParameters.Invoke([parameters]);
        }

        return type.GetConstructor(Flags, Type.EmptyTypes)?.Invoke(null)
            ?? throw new InvalidOperationException($"Rule {type.FullName} needs a parameterless constructor or one taking {nameof(RuleParameters)}.");
    }
}
