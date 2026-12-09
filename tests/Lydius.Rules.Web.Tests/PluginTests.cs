using System.Reflection;
using Lydius.Rules.Web;
using Lydius.Testing;

namespace Lydius.Rules.Web.Tests;

/// <summary>The plugin describes itself: hosts list and configure its rules from its attributes alone (ADR 0040).</summary>
public sealed class PluginTests : PluginContractTests
{
    protected override string PluginId => "lydius.web";

    protected override Assembly PluginAssembly => typeof(MissingAltRule).Assembly;

    protected override IReadOnlyList<string> KnownIds { get; } =
    [
        "css/cleartext-url", "css/duplicate-property", "css/empty-rule",
        "html/cleartext-url", "html/missing-alt", "html/missing-integrity", "html/missing-lang", "html/missing-noopener",
    ];

    protected override IEnumerable<object> CreatedRules => TestRules.All;
}
