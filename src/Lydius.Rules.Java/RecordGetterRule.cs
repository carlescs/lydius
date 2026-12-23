using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>getB()</c> in a record with a component <c>b</c>: callers use both.
/// </summary>
[LydiusRule(
    "java/record-getter",
    FindingKind.Sast,
    "Getter of a record that gives something else",
    Severity.Medium,
    "getB() in a record with a component b: callers use both.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6211",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RecordGetterRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Owner(node) is { Kind: "record_declaration" } record && node.Field("name") is { } name && name.Text.Length > 3 && name.Text.StartsWith("get", StringComparison.Ordinal) && J.Parameters(node).Count == 0 && J.Parameters(record).Exists(p => string.Equals(J.ParameterName(p), name.Text[3..], StringComparison.OrdinalIgnoreCase)) ? At(name, $"The record already has {char.ToLowerInvariant(name.Text[3])}{name.Text[4..]}(). Change that one, or use another name.") : null;
}
