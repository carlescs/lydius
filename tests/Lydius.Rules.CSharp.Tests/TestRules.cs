using Lydius.Analyzers.CSharp.Rules;
using Lydius.Plugins;
using Lydius.Rules.CSharp;

namespace Lydius.Rules.CSharp.Tests;

/// <summary>The plugin's rules, created as a host would.</summary>
internal static class TestRules
{
    public static IReadOnlyList<ICSharpRule> All { get; } = RuleFactory.Create<ICSharpRule>(typeof(WeakHashRule).Assembly);

    /// <summary>Every rule, with the project's complexity maximum set (null leaves the default).</summary>
    public static IReadOnlyList<ICSharpRule> WithMaximum(int? maximum) =>
        maximum is null
            ? All
            : RuleFactory.Create<ICSharpRule>(
                typeof(WeakHashRule).Assembly,
                rule => new RuleParameters(
                    rule.Parameters,
                    rule.Id == "csharp/cyclomatic-complexity"
                        ? new Dictionary<string, System.Text.Json.JsonElement> { ["max"] = System.Text.Json.JsonSerializer.SerializeToElement(maximum) }
                        : null));
}
