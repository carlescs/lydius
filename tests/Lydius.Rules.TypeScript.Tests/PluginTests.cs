using System.Reflection;
using Lydius.Rules.TypeScript;
using Lydius.Testing;

namespace Lydius.Rules.TypeScript.Tests;

/// <summary>The plugin describes itself: hosts list and configure its rules from its attributes alone (ADR 0040).</summary>
public sealed class PluginTests : PluginContractTests
{
    protected override string PluginId => "lydius.typescript";

    protected override Assembly PluginAssembly => typeof(XssRule).Assembly;

    protected override IReadOnlyList<string> KnownIds { get; } =
    [
        "typescript/code-injection", "typescript/command-injection", "typescript/hardcoded-credential", "typescript/insecure-random",
        "typescript/no-explicit-any", "typescript/path-traversal", "typescript/prefer-const", "typescript/prototype-pollution", "typescript/regex-dos", "typescript/sql-injection",
        "typescript/tls-validation-disabled", "typescript/weak-hash", "typescript/xss",
    ];

    protected override IEnumerable<object> CreatedRules => TestRules.All;
}
