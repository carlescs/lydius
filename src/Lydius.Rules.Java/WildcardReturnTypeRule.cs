using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Public methods that return <c>List&lt;?&gt;</c> or <c>List&lt;? extends A&gt;</c>.
/// </summary>
[LydiusRule(
    "java/wildcard-return-type",
    FindingKind.Sast,
    "Wildcard in a return type",
    Severity.Low,
    "Public methods that return List<?> or List<? extends A>.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1452",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class WildcardReturnTypeRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "public") && node.Field("type") is { Kind: "generic_type" } type && type.NamedChildren.FirstOrDefault(c => c.Kind == "type_arguments")?.NamedChildren.Any(a => a.Kind == "wildcard") == true && J.Simple(type) is not ("Class" or "ResponseEntity") && J.Annotation(node, "Override") is null ? At(type, "Callers cannot add to it, and have to write the wildcard too. Name the type.") : null;
}
