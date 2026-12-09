using Lydius.Analyzers.CSharp.Rules;
using Lydius.Plugins;
using Lydius.Rules.CSharp;

namespace Lydius.Rules.CSharp.Tests;

/// <summary>The plugin's rules, created as a host would.</summary>
internal static class TestRules
{
    public static IReadOnlyList<ICSharpRule> All { get; } = RuleFactory.Create<ICSharpRule>(typeof(WeakHashRule).Assembly);

    /// <summary>Every rule, with <paramref name="ruleId"/>'s maximum set (null leaves the default).</summary>
    public static IReadOnlyList<ICSharpRule> WithMaximum(string ruleId, int? maximum)
    {
        if (maximum is null)
            return All;

        var settings = new Dictionary<string, System.Text.Json.JsonElement>
        {
            [ComplexityRule.MaximumParameter] = System.Text.Json.JsonSerializer.SerializeToElement(maximum),
        };

        return RuleFactory.Create<ICSharpRule>(
            typeof(WeakHashRule).Assembly,
            rule => new RuleParameters(rule.Parameters, rule.Id == ruleId ? settings : null));
    }
}
