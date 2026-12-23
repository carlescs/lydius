using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Spring uses the only constructor without it.
/// </summary>
[LydiusRule(
    "java/redundant-autowired",
    FindingKind.Sast,
    "@Autowired on the only constructor",
    Severity.Info,
    "Spring uses the only constructor without it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6829",
    Group = "Spring",
    IsCodeSmell = true)]
public sealed class RedundantAutowiredRule() : JavaNodeRule("constructor_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Autowired") is { } annotation && J.Members(J.Owner(node)).Count(m => m.Kind == "constructor_declaration") == 1 && !J.HasTests(node.Tree) ? At(annotation, "Spring uses the only constructor without it. Remove it.") : null;
}
