using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Test methods whose name starts with a capital, or has <c>_</c> in it.
/// </summary>
[LydiusRule(
    "java/test-method-naming",
    FindingKind.Sast,
    "Test method not in camelCase",
    Severity.Info,
    "Test methods whose name starts with a capital, or has _ in it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3578",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TestMethodNamingRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsTest(node) && node.Field("name") is { } name && (char.IsUpper(name.Text[0]) || name.Text.Contains('_', StringComparison.Ordinal)) ? At(name, "Name it in camelCase like other methods; @DisplayName takes a sentence.") : null;
}
