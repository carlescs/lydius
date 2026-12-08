using System.Reflection;
using Lydius.Plugins;
using Lydius.Rules.CSharp;
using Lydius.Testing;

namespace Lydius.Rules.CSharp.Tests;

/// <summary>The plugin describes itself: hosts list and configure its rules from its attributes alone (ADR 0040).</summary>
public sealed class PluginTests : PluginContractTests
{
    protected override string PluginId => "lydius.csharp";

    protected override Assembly PluginAssembly => typeof(WeakHashRule).Assembly;

    protected override IReadOnlyList<string> KnownIds { get; } =
    [
        "csharp/async-void", "csharp/binary-formatter", "csharp/code-injection", "csharp/command-injection",
        "csharp/complexity", "csharp/csrf-disabled", "csharp/hardcoded-credential", "csharp/input-validation-disabled",
        "csharp/insecure-random", "csharp/jwt-validation-disabled", "csharp/nested-ternary",
        "csharp/null-dereference", "csharp/path-traversal", "csharp/permissive-cors", "csharp/regex-dos",
        "csharp/request-size-limit-disabled", "csharp/sensitive-data-exposure", "csharp/sql-injection", "csharp/ssrf",
        "csharp/sync-over-async", "csharp/tls-validation-disabled", "csharp/unbounded-stackalloc", "csharp/undisposed-field",
        "csharp/undisposed-local", "csharp/unobserved-task", "csharp/unrestricted-file-upload", "csharp/weak-cipher",
        "csharp/weak-hash", "csharp/xss", "csharp/xxe",
    ];

    protected override IEnumerable<object> CreatedRules => TestRules.All;

    [Fact]
    public void The_complexity_calculation_and_maximum_are_parameters()
    {
        var parameters = RuleMetadata.Of(typeof(ComplexityRule)).Parameters;

        Assert.Equal(2, parameters.Count);

        var calculation = Assert.Single(parameters, p => p.Name == ComplexityRule.CalculationParameter);
        Assert.Equal(RuleParameterType.Choice, calculation.Type);
        Assert.Equal(ComplexityRule.CyclomaticCalculation, calculation.Default!.Value.GetString());
        Assert.Equal([ComplexityRule.CyclomaticCalculation, ComplexityRule.CognitiveCalculation], calculation.Options);

        var maximum = Assert.Single(parameters, p => p.Name == ComplexityRule.MaximumParameter);
        Assert.Equal((ComplexityRule.MaximumParameter, RuleParameterType.Integer, 1d, 1000d), (maximum.Name, maximum.Type, maximum.Minimum, maximum.Maximum));
        Assert.Equal(ComplexityRule.DefaultMaximum, maximum.Default!.Value.GetInt32());
    }
}
