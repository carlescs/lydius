using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Two TestNG <c>@DataProvider</c> methods of a class with the same name: only one is used.
/// </summary>
[LydiusRule(
    "java/duplicate-data-provider",
    FindingKind.Sast,
    "Data provider name used twice",
    Severity.Medium,
    "Two TestNG @DataProvider methods of a class with the same name: only one is used.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9389",
    Group = "Tests")]
public sealed class DuplicateDataProviderRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Name(node) is { } name && J.Members(J.Owner(node)).Where(m => m.Kind == "method_declaration").TakeWhile(m => !m.Equals(node)).Any(m => Name(m) == name) ? At(node.Field("name")!, $"There is another data provider {name}, and only one is used. Give it another name.") : null;

    private static string? Name(JavaNode method) => J.Annotation(method, "DataProvider") is { } provider ? J.Text(J.Element(provider, "name")) ?? method.Field("name")?.Text : null;
}
