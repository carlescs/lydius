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
        "csharp/async-void", "csharp/binary-formatter", "csharp/code-injection", "csharp/cognitive-complexity",
        "csharp/command-injection", "csharp/csrf-disabled", "csharp/cyclomatic-complexity", "csharp/disposed-object-returned", "csharp/empty-catch",
        "csharp/hardcoded-credential", "csharp/high-coupling", "csharp/input-validation-disabled", "csharp/insecure-cookie",
        "csharp/insecure-random", "csharp/jwt-validation-disabled", "csharp/lock-on-this", "csharp/low-cohesion", "csharp/missing-authorization", "csharp/missing-base-dispose",
        "csharp/missing-namespace", "csharp/missing-suppress-finalize", "csharp/nested-ternary",
        "csharp/null-dereference", "csharp/open-redirect", "csharp/path-traversal", "csharp/permissive-cors", "csharp/prefer-async", "csharp/regex-dos",
        "csharp/request-size-limit-disabled", "csharp/sensitive-data-exposure", "csharp/sql-injection", "csharp/ssrf",
        "csharp/sync-over-async", "csharp/task-outlives-using", "csharp/tls-validation-disabled", "csharp/todo-comment", "csharp/type-name-handling", "csharp/unbounded-stackalloc",
        "csharp/undisposed-field", "csharp/undisposed-local", "csharp/unobserved-task", "csharp/unrestricted-file-upload", "csharp/use-after-dispose",
        "csharp/weak-cipher", "csharp/weak-hash", "csharp/xss", "csharp/xxe",
    ];

    protected override IEnumerable<object> CreatedRules => TestRules.All;

    [Theory]
    [InlineData(typeof(CyclomaticComplexityRule))]
    [InlineData(typeof(CognitiveComplexityRule))]
    public void Each_complexity_rule_has_its_own_maximum(Type rule)
    {
        var maximum = Assert.Single(RuleMetadata.Of(rule).Parameters);

        Assert.Equal((ComplexityRule.MaximumParameter, RuleParameterType.Integer, 1d, 1000d), (maximum.Name, maximum.Type, maximum.Minimum, maximum.Maximum));
        Assert.Equal(ComplexityRule.DefaultMaximum, maximum.Default!.Value.GetInt32());
    }
}
