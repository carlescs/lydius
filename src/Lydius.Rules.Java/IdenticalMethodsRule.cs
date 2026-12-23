using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods of a class with the same code, of three lines or more.
/// </summary>
[LydiusRule(
    "java/identical-methods",
    FindingKind.Sast,
    "Two methods with the same body",
    Severity.Low,
    "Methods of a class with the same code, of three lines or more.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4144",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class IdenticalMethodsRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("body") is { } body && J.Statements(body).Count > 1 && body.EndLine - body.StartLine > 2 && J.Members(J.Owner(node)).TakeWhile(m => !m.Equals(node)).FirstOrDefault(m => m.Kind == "method_declaration" && J.Same(m.Field("body"), body) && J.Same(m.Field("type"), node.Field("type")) && m.Field("parameters")!.Text == node.Field("parameters")!.Text) is { } same ? At(node.Field("name")!, $"This does the same as {same.Field("name")!.Text}. Call it, or fix the copy.") : null;
}
