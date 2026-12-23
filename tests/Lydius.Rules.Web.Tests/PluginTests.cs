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
        "css/calc-spacing", "css/cleartext-url", "css/commented-out-code", "css/custom-property-without-var",
        "css/deprecated-feature", "css/duplicate-font", "css/duplicate-import", "css/duplicate-keyframe",
        "css/duplicate-property", "css/duplicate-selector", "css/empty-comment", "css/empty-file", "css/empty-rule",
        "css/extra-semicolon", "css/focus-outline-removed", "css/important", "css/important-in-keyframes",
        "css/invalid-at-rule-prelude", "css/invalid-descriptor-value", "css/invalid-gradient-direction",
        "css/invalid-grid-areas", "css/invalid-hex-color", "css/invalid-keyword", "css/invalid-media-value",
        "css/irregular-whitespace", "css/late-import", "css/line-comment", "css/low-contrast", "css/misplaced-declaration",
        "css/missing-font-display", "css/missing-generic-font", "css/motion-without-preference", "css/nesting-without-parent",
        "css/orientation-lock", "css/prefixed-at-rule", "css/redundant-nesting", "css/shorthand-overrides",
        "css/specificity-order", "css/transition-all", "css/unknown-annotation", "css/unknown-at-rule",
        "css/unknown-descriptor", "css/unknown-element-selector", "css/unknown-function", "css/unknown-media-feature",
        "css/unknown-property", "css/unknown-pseudo-class", "css/unknown-pseudo-element", "css/unknown-unit",
        "css/unmatchable-nth", "html/access-key", "html/ambiguous-link", "html/aria-activedescendant-not-focusable",
        "html/aria-hidden-focusable", "html/aria-role-attribute", "html/auto-escape-disabled", "html/autofocus",
        "html/autoplay", "html/cleartext-url", "html/click-without-key", "html/commented-out-code", "html/distracting-element",
        "html/duplicate-id", "html/empty-heading", "html/file-too-long", "html/form-method", "html/header-without-scope",
        "html/image-without-size", "html/ineffective-sandbox", "html/inline-script-too-long", "html/inline-style",
        "html/inline-text-spacing", "html/interactive-role-on-structure", "html/invalid-aria-role", "html/invalid-aria-value",
        "html/invalid-autocomplete", "html/javascript-url", "html/label-not-in-name", "html/label-without-control",
        "html/layout-table-with-headers", "html/link-as-button", "html/list-item-outside-list", "html/media-without-captions",
        "html/meta-refresh", "html/misplaced-legend", "html/missing-alt", "html/missing-aria-property",
        "html/missing-button-name", "html/missing-doctype", "html/missing-favicon", "html/missing-frame-title",
        "html/missing-header-reference", "html/missing-integrity", "html/missing-label", "html/missing-lang",
        "html/missing-link-name", "html/missing-noopener", "html/missing-title", "html/mouse-without-keyboard",
        "html/nested-script", "html/object-without-content", "html/obsolete-attribute", "html/obsolete-element",
        "html/password-in-get-form", "html/positive-tabindex", "html/prefer-native-element", "html/redundant-alt",
        "html/redundant-role", "html/role-without-focus", "html/scope-on-cell", "html/srcset-without-descriptor",
        "html/tabindex-on-static-element", "html/table-without-headers", "html/todo-comment", "html/unclosed-element",
        "html/unknown-aria-attribute", "html/unnamed-landmark", "html/unsupported-aria-property", "html/weak-csp",
        "html/webview-without-protection", "html/zoom-disabled",
    ];

    protected override IEnumerable<object> CreatedRules => TestRules.All;
}
