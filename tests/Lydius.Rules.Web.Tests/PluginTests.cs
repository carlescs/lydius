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
        "css/cleartext-url", "css/duplicate-property", "css/empty-rule", "css/focus-outline-removed", "css/invalid-hex-color",
        "css/orientation-lock", "css/unknown-unit",
        "html/aria-hidden-focusable", "html/cleartext-url", "html/distracting-element", "html/ineffective-sandbox",
        "html/inline-text-spacing", "html/invalid-aria-role", "html/javascript-url", "html/meta-refresh", "html/missing-alt",
        "html/missing-button-name", "html/missing-frame-title", "html/missing-integrity", "html/missing-label", "html/missing-lang",
        "html/missing-link-name", "html/missing-noopener", "html/missing-title", "html/password-in-get-form",
        "html/positive-tabindex", "html/unknown-aria-attribute", "html/zoom-disabled",
    ];

    protected override IEnumerable<object> CreatedRules => TestRules.All;
}
