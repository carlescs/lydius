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
        "csharp/csrf-disabled", "csharp/cyclomatic-complexity", "csharp/hardcoded-credential", "csharp/input-validation-disabled",
        "csharp/insecure-random", "csharp/jwt-validation-disabled", "csharp/nested-ternary",
        "csharp/null-dereference", "csharp/path-traversal", "csharp/permissive-cors", "csharp/regex-dos",
        "csharp/request-size-limit-disabled", "csharp/sensitive-data-exposure", "csharp/sql-injection", "csharp/ssrf",
        "csharp/sync-over-async", "csharp/tls-validation-disabled", "csharp/unbounded-stackalloc", "csharp/undisposed-field",
        "csharp/undisposed-local", "csharp/unobserved-task", "csharp/unrestricted-file-upload", "csharp/weak-cipher",
        "csharp/weak-hash", "csharp/xss", "csharp/xxe",
    ];

    protected override IEnumerable<object> CreatedRules => TestRules.All;

    [Fact]
    public void The_complexity_maximum_is_a_parameter()
    {
        var parameter = Assert.Single(RuleMetadata.Of(typeof(CyclomaticComplexityRule)).Parameters);

        Assert.Equal((CyclomaticComplexityRule.MaximumParameter, RuleParameterType.Integer, 1d, 1000d), (parameter.Name, parameter.Type, parameter.Minimum, parameter.Maximum));
        Assert.Equal(CyclomaticComplexityRule.DefaultMaximum, parameter.Default!.Value.GetInt32());
    }
}
