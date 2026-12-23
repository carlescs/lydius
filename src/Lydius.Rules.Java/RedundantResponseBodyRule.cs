using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@RestController</c> already adds it.
/// </summary>
[LydiusRule(
    "java/redundant-response-body",
    FindingKind.Sast,
    "@ResponseBody in a @RestController",
    Severity.Info,
    "@RestController already adds it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6837",
    Group = "Spring",
    IsCodeSmell = true)]
public sealed class RedundantResponseBodyRule() : JavaNodeRule("method_declaration", "class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Annotation(node, "ResponseBody") is { } annotation && J.Annotation(node.Kind == "class_declaration" ? node : J.Owner(node), "RestController") is not null)
        {
            return At(annotation, "@RestController already adds it. Remove it.");
        }

        return null;
    }
}
