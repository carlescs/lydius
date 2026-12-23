using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>map.computeIfAbsent(id, ArrayList::new)</c> with a number as the key makes a list with that many places.
/// </summary>
[LydiusRule(
    "java/constructor-takes-key",
    FindingKind.Sast,
    "Collection sized by its key",
    Severity.Low,
    "map.computeIfAbsent(id, ArrayList::new) with a number as the key makes a list with that many places.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5329",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class ConstructorTakesKeyRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "computeIfAbsent" && J.Args(node) is [_, { Kind: "method_reference" } reference] && reference.Text.Replace("<>", string.Empty, StringComparison.Ordinal) is "ArrayList::new" or "HashSet::new" or "HashMap::new" or "LinkedHashMap::new" or "LinkedHashSet::new" or "StringBuilder::new" && J.TypeOf(J.Receiver(node))?.NamedChildren.FirstOrDefault(c => c.Kind == "type_arguments")?.NamedChildren.FirstOrDefault()?.Text is "Integer" ? At(reference, "The key becomes the size. Write a lambda: k -> new ….") : null;
}
