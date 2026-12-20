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
        "csharp/abstract-public-constructor", "csharp/anonymous-unsubscribe", "csharp/async-void", "csharp/binary-formatter",
        "csharp/broken-for-loop", "csharp/caller-info-order", "csharp/cleartext-protocol", "csharp/code-injection",
        "csharp/cognitive-complexity", "csharp/collapsible-if", "csharp/collection-passed-to-itself", "csharp/collection-size-check",
        "csharp/command-injection", "csharp/csrf-disabled", "csharp/custom-crypto", "csharp/cyclomatic-complexity",
        "csharp/dangerous-get-handle", "csharp/debug-assert-side-effect", "csharp/default-field-initializer",
        "csharp/disposed-object-returned", "csharp/doubled-prefix-operator", "csharp/duplicate-condition", "csharp/empty-catch",
        "csharp/empty-database-password", "csharp/empty-method", "csharp/empty-statement", "csharp/equals-without-gethashcode",
        "csharp/exception-not-thrown", "csharp/finalizer-throws", "csharp/flags-enum-values", "csharp/float-equality",
        "csharp/hardcoded-credential", "csharp/hardcoded-signing-key", "csharp/high-coupling", "csharp/identical-branches",
        "csharp/identical-operands", "csharp/ignored-return-value", "csharp/infinite-recursion", "csharp/input-validation-disabled",
        "csharp/insecure-cookie", "csharp/insecure-random", "csharp/insecure-temp-file", "csharp/integer-division-to-float",
        "csharp/invalid-format-string", "csharp/invalid-regex", "csharp/inverted-boolean-check", "csharp/jwt-validation-disabled",
        "csharp/lock-on-this", "csharp/low-cohesion", "csharp/missing-authorization", "csharp/missing-base-dispose",
        "csharp/missing-namespace", "csharp/missing-suppress-finalize", "csharp/nan-comparison", "csharp/nested-ternary",
        "csharp/non-flags-enum-bitwise", "csharp/null-dereference", "csharp/open-redirect", "csharp/overwritten-element",
        "csharp/path-traversal", "csharp/permissive-cors", "csharp/predictable-iv", "csharp/prefer-async",
        "csharp/redundant-boolean-literal", "csharp/redundant-jump", "csharp/regex-dos", "csharp/request-size-limit-disabled",
        "csharp/reversed-operator", "csharp/self-assignment", "csharp/sensitive-data-exposure", "csharp/shift-out-of-range",
        "csharp/single-iteration-loop", "csharp/sql-injection", "csharp/sql-missing-whitespace", "csharp/ssrf",
        "csharp/sync-over-async", "csharp/task-outlives-using", "csharp/thread-static-misuse", "csharp/thread-suspend-resume",
        "csharp/tls-validation-disabled", "csharp/todo-comment", "csharp/too-many-parameters", "csharp/type-name-handling",
        "csharp/unauthenticated-ldap", "csharp/unbounded-stackalloc", "csharp/unchecked-stream-read", "csharp/undisposed-field",
        "csharp/undisposed-local", "csharp/unexpected-null-return", "csharp/unobserved-task", "csharp/unreleased-lock",
        "csharp/unrestricted-file-upload", "csharp/unsafe-code", "csharp/unsafe-lock-object", "csharp/use-after-dispose",
        "csharp/useless-catch", "csharp/useless-increment", "csharp/utility-class-constructor",
        "csharp/value-type-reference-equals", "csharp/weak-cipher", "csharp/weak-crypto-key", "csharp/weak-hash",
        "csharp/weak-password-hashing", "csharp/weak-tls-protocol", "csharp/world-accessible-file", "csharp/xss", "csharp/xxe",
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
