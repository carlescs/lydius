using System.Reflection;
using Lydius.Rules.Go;
using Lydius.Testing;

namespace Lydius.Rules.Go.Tests;

/// <summary>The plugin describes itself: hosts list and configure its rules from its attributes alone (ADR 0040).</summary>
public sealed class PluginTests : PluginContractTests
{
    protected override string PluginId => "lydius.go";

    protected override Assembly PluginAssembly => typeof(SqlInjectionRule).Assembly;

    protected override IReadOnlyList<string> KnownIds { get; } =
    [
        "go/anonymous-struct", "go/argument-injection", "go/blank-import-without-comment", "go/busy-wait",
        "go/bytes-compare-equality", "go/cancel-not-deferred", "go/check-then-create-file", "go/cleartext-protocol",
        "go/cognitive-complexity", "go/command-from-path", "go/command-injection", "go/complex-condition",
        "go/constant-condition", "go/context-ignored", "go/context-in-struct", "go/debug-in-production",
        "go/deep-nesting", "go/duplicate-branch", "go/duplicate-import", "go/duplicate-string-literal",
        "go/else-if-without-else", "go/empty-block", "go/empty-comment", "go/empty-function", "go/empty-statement",
        "go/environment-from-request", "go/fatal-in-goroutine", "go/file-too-long", "go/function-naming",
        "go/function-too-long", "go/hardcoded-credential", "go/hardcoded-ip", "go/identical-functions",
        "go/identical-operands", "go/insecure-cookie", "go/insecure-random", "go/insecure-temp-file",
        "go/interface-data", "go/interface-naming", "go/inverted-boolean-check", "go/jwt-validation-disabled",
        "go/line-too-long", "go/log-injection", "go/long-switch-case", "go/missing-license-header",
        "go/narrow-if-variable", "go/nested-switch", "go/octal-literal", "go/open-redirect", "go/path-traversal",
        "go/predictable-iv", "go/public-writable-directory", "go/redundant-boolean-literal", "go/redundant-parentheses",
        "go/reflection-injection", "go/repeated-condition", "go/response-body-not-closed", "go/reversed-operator",
        "go/same-branches", "go/self-assignment", "go/separate-imports", "go/server-side-request-forgery",
        "go/several-statements-per-line", "go/shadowed-builtin", "go/sql-injection", "go/stack-trace-disclosed",
        "go/switch-without-default", "go/tls-validation-disabled", "go/todo-comment", "go/too-many-parameters",
        "go/too-many-switch-cases", "go/transaction-without-rollback", "go/ungrouped-parameters",
        "go/unnecessary-semicolon", "go/unreachable-code", "go/unsafe-deserialization", "go/variable-naming",
        "go/weak-cipher", "go/weak-crypto-key", "go/weak-hash", "go/weak-password-hashing", "go/weak-tls-protocol",
        "go/world-accessible-file", "go/xpath-injection", "go/zip-slip",
    ];

    protected override IEnumerable<object> CreatedRules => TestRules.All;
}
