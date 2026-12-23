using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>boolean getX()</c> methods.
/// </summary>
[LydiusRule(
    "java/boolean-method-naming",
    FindingKind.Sast,
    "Boolean getter without is or has",
    Severity.Info,
    "boolean getX() methods.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2047",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class BooleanMethodNamingRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("type")?.Kind == "boolean_type" && node.Field("name") is { } name && name.Text.Length > 3 && name.Text.StartsWith("get", StringComparison.Ordinal) && char.IsUpper(name.Text[3]) && J.Parameters(node).Count == 0 && J.Annotation(node, "Override") is null ? At(name, $"Name it is{name.Text[3..]} or has{name.Text[3..]}.") : null;
}
