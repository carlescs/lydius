using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods whose name is not camelCase (test methods are left out).
/// </summary>
[LydiusRule(
    "java/method-naming",
    FindingKind.Sast,
    "Method name in another style",
    Severity.Low,
    "Methods whose name is not camelCase (test methods are left out).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-100",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MethodNamingRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { } name && !Regex.IsMatch(name.Text, "^[a-z][a-zA-Z0-9]*$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)) && !J.IsTest(node) && J.Annotation(node, "Override") is null ? At(name, "Java writes method names in camelCase.") : null;
}
