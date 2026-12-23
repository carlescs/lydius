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
        "csharp/absolute-action-route", "csharp/abstract-class-as-interface", "csharp/abstract-public-constructor",
        "csharp/accessor-of-another-field", "csharp/action-without-verb", "csharp/anonymous-unsubscribe",
        "csharp/any-instead-of-contains", "csharp/api-controller-base", "csharp/array-covariance", "csharp/assembly-load-from",
        "csharp/assignment-in-expression", "csharp/async-suffix", "csharp/async-void", "csharp/attribute-without-usage",
        "csharp/backslash-in-route", "csharp/base-object-identity", "csharp/binary-formatter", "csharp/broken-for-loop",
        "csharp/caller-info-argument", "csharp/caller-info-order", "csharp/cancellation-token-not-passed",
        "csharp/captured-dictionary-key", "csharp/cast-to-implementation", "csharp/catch-all",
        "csharp/check-before-same-assignment", "csharp/cleartext-protocol", "csharp/clock-for-timing", "csharp/code-injection",
        "csharp/cognitive-complexity", "csharp/collapsible-if", "csharp/collection-copied-by-property",
        "csharp/collection-passed-to-itself", "csharp/collection-size-check", "csharp/command-from-path",
        "csharp/command-injection", "csharp/commented-out-code", "csharp/comparable-without-operators",
        "csharp/complex-condition", "csharp/console-output", "csharp/constant-assertion", "csharp/constant-method",
        "csharp/control-character-in-literal", "csharp/could-be-const", "csharp/could-be-static", "csharp/count-instead-of-any",
        "csharp/coverage-exclusion-without-reason", "csharp/csrf-disabled", "csharp/custom-crypto",
        "csharp/cyclomatic-complexity", "csharp/dangerous-get-handle", "csharp/datetime-primary-key",
        "csharp/datetime-without-kind", "csharp/debug-assert-side-effect", "csharp/debugger-display-member",
        "csharp/deep-inheritance", "csharp/deep-nesting", "csharp/default-argument", "csharp/default-case-in-the-middle",
        "csharp/default-field-initializer", "csharp/default-value-evaluated-once", "csharp/delegate-subtraction",
        "csharp/dispose-pattern", "csharp/dispose-without-interface", "csharp/disposed-object-returned",
        "csharp/disposed-twice", "csharp/doubled-prefix-operator", "csharp/dropped-object", "csharp/duplicate-branch",
        "csharp/duplicate-cast", "csharp/duplicate-condition", "csharp/duplicate-log-placeholder",
        "csharp/duplicate-string-literal", "csharp/else-if-without-else", "csharp/empty-block", "csharp/empty-catch",
        "csharp/empty-class", "csharp/empty-comment", "csharp/empty-database-password", "csharp/empty-finalizer",
        "csharp/empty-guid-creation", "csharp/empty-interface", "csharp/empty-method", "csharp/empty-namespace",
        "csharp/empty-statement", "csharp/empty-string-comparison", "csharp/enum-storage", "csharp/equality-operator-on-class",
        "csharp/equals-without-gethashcode", "csharp/equals-without-iequatable", "csharp/event-handler-signature",
        "csharp/event-never-raised", "csharp/exception-constructors", "csharp/exception-not-logged",
        "csharp/exception-not-thrown", "csharp/exit-call", "csharp/expected-exception-attribute", "csharp/exposed-list",
        "csharp/exposed-pointer", "csharp/extension-on-object", "csharp/field-as-local", "csharp/field-could-be-readonly",
        "csharp/field-differs-by-case", "csharp/file-too-long", "csharp/filter-after-sort", "csharp/finalizer-throws",
        "csharp/flags-enum-values", "csharp/flags-on-plain-enum", "csharp/flags-zero-name", "csharp/float-equality",
        "csharp/for-as-while", "csharp/foreach-hidden-cast", "csharp/forgiven-default", "csharp/format-without-arguments",
        "csharp/formattable-string", "csharp/gc-collect", "csharp/general-exception-thrown",
        "csharp/generic-compared-with-null", "csharp/get-executing-assembly", "csharp/get-method-as-property", "csharp/goto",
        "csharp/handle-without-finalizer", "csharp/hardcoded-credential", "csharp/hardcoded-date-format", "csharp/hardcoded-ip",
        "csharp/hardcoded-signing-key", "csharp/hardcoded-uri", "csharp/hash-of-mutable-field", "csharp/hidden-base-method",
        "csharp/hidden-exception-type", "csharp/high-coupling", "csharp/http-client-per-request", "csharp/identical-branches",
        "csharp/identical-methods", "csharp/identical-operands", "csharp/ignored-include", "csharp/ignored-return-value",
        "csharp/ignored-setter-value", "csharp/ignored-test", "csharp/incomplete-assertion", "csharp/increment-in-expression",
        "csharp/index-of-positive", "csharp/infinite-recursion", "csharp/input-validation-disabled", "csharp/insecure-cookie",
        "csharp/insecure-random", "csharp/insecure-temp-file", "csharp/integer-division-to-float",
        "csharp/invalid-format-string", "csharp/invalid-log-template", "csharp/invalid-regex", "csharp/invalid-test-signature",
        "csharp/inverted-boolean-check", "csharp/irregular-digit-groups", "csharp/joined-conditionals",
        "csharp/js-invokable-not-public", "csharp/jwt-validation-disabled", "csharp/keyword-as-name", "csharp/late-async-check",
        "csharp/late-iterator-check", "csharp/linked-list-ends", "csharp/linq-instead-of-index", "csharp/list-method",
        "csharp/local-function-not-static", "csharp/local-time-stored", "csharp/lock-on-this", "csharp/log-and-rethrow",
        "csharp/log-placeholder-naming", "csharp/log-placeholder-order", "csharp/log-template-not-constant",
        "csharp/logger-of-another-class", "csharp/long-switch-case", "csharp/loop-as-linq", "csharp/loop-counter-changed",
        "csharp/low-cohesion", "csharp/lowercase-long-suffix", "csharp/lowercase-normalization", "csharp/magic-number",
        "csharp/member-naming", "csharp/mergeable-try", "csharp/method-too-long", "csharp/misleading-exception-name",
        "csharp/misleading-indentation", "csharp/mismatched-lock-release", "csharp/missing-authorization",
        "csharp/missing-base-dispose", "csharp/missing-braces", "csharp/missing-configure-await", "csharp/missing-namespace",
        "csharp/missing-stathread", "csharp/missing-string-comparison", "csharp/missing-suppress-finalize",
        "csharp/misused-parameter-attribute", "csharp/model-state-not-checked", "csharp/modulus-equality",
        "csharp/multidimensional-array", "csharp/mutable-public-field", "csharp/nan-comparison", "csharp/narrowing-migration",
        "csharp/nested-block", "csharp/nested-generic-parameter", "csharp/nested-switch", "csharp/nested-ternary",
        "csharp/non-flags-enum-bitwise", "csharp/non-short-circuit", "csharp/not-implemented", "csharp/null-check-with-is",
        "csharp/null-collection-returned", "csharp/null-dereference", "csharp/null-event-arguments",
        "csharp/null-reference-caught", "csharp/number-without-separators", "csharp/object-as-lock",
        "csharp/obsolete-without-explanation", "csharp/open-redirect", "csharp/optional-argument-not-passed-to-base",
        "csharp/out-parameter", "csharp/outdated-base-type", "csharp/overlapping-overloads", "csharp/overloads-apart",
        "csharp/override-default-changed", "csharp/overwritten-assignment", "csharp/overwritten-element",
        "csharp/overwritten-initializer", "csharp/parameter-named-like-method", "csharp/parameter-overwritten",
        "csharp/parameter-renamed-in-override", "csharp/params-changed-in-override", "csharp/parse-without-culture",
        "csharp/path-traversal", "csharp/permissive-cors", "csharp/permissive-csp", "csharp/pointless-comparison",
        "csharp/predictable-iv", "csharp/prefer-async", "csharp/prefer-datetimeoffset", "csharp/private-class-not-sealed",
        "csharp/property-and-get-method", "csharp/protected-in-sealed", "csharp/public-constant", "csharp/public-field",
        "csharp/public-native-method", "csharp/public-writable-directory", "csharp/pure-void-method", "csharp/raw-request-data",
        "csharp/redundant-base-type", "csharp/redundant-boolean-literal", "csharp/redundant-cast",
        "csharp/redundant-collection-copy", "csharp/redundant-constructor", "csharp/redundant-default-case",
        "csharp/redundant-jump", "csharp/redundant-modifier", "csharp/redundant-params-array", "csharp/redundant-parentheses",
        "csharp/redundant-property-name", "csharp/redundant-tostring", "csharp/reference-equality",
        "csharp/reflection-of-private-members", "csharp/regex-dos", "csharp/repeated-condition", "csharp/repeated-order-by",
        "csharp/request-size-limit-disabled", "csharp/reserved-enum-member", "csharp/rethrow-loses-stack",
        "csharp/reversed-operator", "csharp/roundabout-linq", "csharp/roundabout-null-default", "csharp/roundabout-type-check",
        "csharp/route-only-on-actions", "csharp/self-assignment", "csharp/sensitive-data-exposure",
        "csharp/several-collection-includes", "csharp/several-declarations", "csharp/several-key-attributes",
        "csharp/shadowed-field", "csharp/shadowed-outer-member", "csharp/shift-out-of-range", "csharp/single-character-string",
        "csharp/single-iteration-loop", "csharp/sleep-in-test", "csharp/small-switch", "csharp/sorted-set-min-max",
        "csharp/split-declaration", "csharp/sql-injection", "csharp/sql-missing-whitespace", "csharp/ssrf",
        "csharp/static-constructor", "csharp/static-field-order", "csharp/static-in-generic-type",
        "csharp/static-written-by-instance", "csharp/string-concatenation-in-loop", "csharp/struct-without-equatable",
        "csharp/substring-before-search", "csharp/suppressed-warning", "csharp/swapped-arguments",
        "csharp/swapped-assertion-arguments", "csharp/switch-without-default", "csharp/sync-over-async",
        "csharp/task-outlives-using", "csharp/test-class-without-tests", "csharp/test-without-assertion",
        "csharp/this-escapes-constructor", "csharp/thread-static-misuse", "csharp/thread-suspend-resume",
        "csharp/throw-in-finally", "csharp/throwing-getter", "csharp/time-zone-converter", "csharp/tls-validation-disabled",
        "csharp/todo-comment", "csharp/too-many-parameters", "csharp/too-many-switch-cases", "csharp/too-many-type-parameters",
        "csharp/trivial-property", "csharp/type-name-handling", "csharp/type-named-like-framework", "csharp/type-naming",
        "csharp/type-suffix", "csharp/type-test-on-this", "csharp/unassigned-field", "csharp/unauthenticated-ldap",
        "csharp/unbounded-stackalloc", "csharp/unchecked-stream-read", "csharp/unchecked-sum", "csharp/undisposed-field",
        "csharp/undisposed-local", "csharp/undocumented-response", "csharp/unexpected-null-return", "csharp/unexpected-throw",
        "csharp/uninferable-type-parameter", "csharp/uninstantiable-class", "csharp/unix-epoch", "csharp/unobserved-task",
        "csharp/unread-private-field", "csharp/unreleased-lock", "csharp/unrestricted-file-upload", "csharp/unsafe-code",
        "csharp/unsafe-lock-object", "csharp/unsealed-attribute", "csharp/unsealed-equatable",
        "csharp/unsupported-query-parameter-type", "csharp/unused-local", "csharp/unused-parameter",
        "csharp/unused-private-member", "csharp/unused-return-value", "csharp/unused-stringbuilder",
        "csharp/unused-type-parameter", "csharp/unusual-indexer", "csharp/uri-as-string", "csharp/use-after-dispose",
        "csharp/useless-bit-operation", "csharp/useless-catch", "csharp/useless-increment", "csharp/useless-override",
        "csharp/useless-suppress-finalize", "csharp/utility-class-constructor", "csharp/value-task-misuse",
        "csharp/value-type-reference-equals", "csharp/varargs", "csharp/virtual-call-in-constructor", "csharp/virtual-event",
        "csharp/weak-cipher", "csharp/weak-crypto-key", "csharp/weak-hash", "csharp/weak-password-hashing",
        "csharp/weak-tls-protocol", "csharp/world-accessible-file", "csharp/write-only-property", "csharp/wrong-argument-name",
        "csharp/xml-signature-key", "csharp/xss", "csharp/xxe",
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
