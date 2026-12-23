using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>&lt;Context.Provider value={{ … }}&gt;</c>: everything that uses the context renders again each time.
/// </summary>
[LydiusRule(
    "typescript/unstable-context-value",
    FindingKind.Sast,
    "Context value created on every render",
    Severity.Medium,
    "<Context.Provider value={{ … }}>: everything that uses the context renders again each time.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6481",
    Group = "React",
    IsCodeSmell = true)]
public sealed class UnstableContextValueRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node).EndsWith(".Provider", StringComparison.Ordinal) && Jsx.ValueNode(Jsx.Attribute(node, "value")) is { Kind: "object" or "array" or "arrow_function" or "function_expression" or "new_expression" } value && Calls.EnclosingFunction(node) is not null && !Ts.IsInTest(node) ? At(value, "Everything that reads the context renders again each time. Keep the value with useMemo.") : null;
}
