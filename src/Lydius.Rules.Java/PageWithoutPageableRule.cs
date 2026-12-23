using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Repository methods that return <c>Page</c> or <c>Slice</c> without a <c>Pageable</c> parameter: the application
/// does not start.
/// </summary>
[LydiusRule(
    "java/page-without-pageable",
    FindingKind.Sast,
    "Page without a Pageable",
    Severity.High,
    "Repository methods that return Page or Slice without a Pageable parameter: the application does not start.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-7186",
    Group = "Spring",
    IsCodeSmell = true)]
public sealed class PageWithoutPageableRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Kind == "interface_body" && J.Simple(node.Field("type")) is "Page" or "Slice" && node.Tree.Text.Contains("org.springframework.data", StringComparison.Ordinal) && node.Field("body") is null && !J.Parameters(node).Exists(p => J.Simple(p.Field("type")) is "Pageable" or "PageRequest" or "ScrollPosition") && J.Interfaces(J.Owner(node)).Any(i => J.Simple(i).EndsWith("Repository", StringComparison.Ordinal)) ? At(node.Field("name")!, "The application does not start. Add a Pageable parameter.") : null;
}
