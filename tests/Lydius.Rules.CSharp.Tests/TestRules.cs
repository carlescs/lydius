using Lydius.Analyzers.CSharp.Rules;
using Lydius.Plugins;
using Lydius.Rules.CSharp;

namespace Lydius.Rules.CSharp.Tests;

/// <summary>The plugin's rules, created as a host would.</summary>
internal static class TestRules
{
    public static IReadOnlyList<ICSharpRule> All { get; } = RuleFactory.Create<ICSharpRule>(typeof(WeakHashRule).Assembly);

    /// <summary>Every rule, with the project's complexity maximum and calculation set (null leaves defaults).</summary>
    public static IReadOnlyList<ICSharpRule> WithMaximum(int? maximum, string? calculation = null)
    {
        if (maximum is null && calculation is null)
            return All;

        var settings = new Dictionary<string, System.Text.Json.JsonElement>();
        if (maximum is not null)
            settings[ComplexityRule.MaximumParameter] = System.Text.Json.JsonSerializer.SerializeToElement(maximum);
        if (calculation is not null)
            settings[ComplexityRule.CalculationParameter] = System.Text.Json.JsonSerializer.SerializeToElement(calculation);

        return RuleFactory.Create<ICSharpRule>(
            typeof(WeakHashRule).Assembly,
            rule => new RuleParameters(
                rule.Parameters,
                rule.Id == ComplexityRule.RuleId ? settings : null));
    }
}
