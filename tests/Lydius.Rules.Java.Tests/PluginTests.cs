using System.Reflection;
using Lydius.Rules.Java;
using Lydius.Testing;

namespace Lydius.Rules.Java.Tests;

/// <summary>The plugin describes itself: hosts list and configure its rules from its attributes alone (ADR 0040).</summary>
public sealed class PluginTests : PluginContractTests
{
    protected override string PluginId => "lydius.java";

    protected override Assembly PluginAssembly => typeof(SqlInjectionRule).Assembly;

    protected override IReadOnlyList<string> KnownIds { get; } =
    [
        "java/command-injection", "java/empty-catch", "java/hardcoded-credential", "java/insecure-random", "java/path-traversal",
        "java/sql-injection", "java/ssrf", "java/tls-validation-disabled", "java/unsafe-deserialization", "java/weak-cipher",
        "java/weak-hash", "java/xxe",
    ];

    protected override IEnumerable<object> CreatedRules => TestRules.All;
}
