using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes named <c>…Service</c>, <c>…Repository</c> or <c>…Controller</c> with <c>@Component</c>.
/// </summary>
[LydiusRule(
    "java/generic-component",
    FindingKind.Sast,
    "@Component on a service, repository or controller",
    Severity.Info,
    "Classes named …Service, …Repository or …Controller with @Component.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5673",
    Group = "Spring",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class GenericComponentRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Component") is { } annotation && node.Field("name")!.Text is { } name && Names.FirstOrDefault(n => name.EndsWith(n, StringComparison.Ordinal)) is { } kind ? At(annotation, $"Use @{kind}, which says what it is.") : null;

    private static readonly string[] Names = ["Service", "Repository", "Controller"];
}
