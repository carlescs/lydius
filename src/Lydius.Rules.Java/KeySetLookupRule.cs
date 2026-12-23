using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>for (K k : map.keySet()) { map.get(k) }</c>.
/// </summary>
[LydiusRule(
    "java/key-set-lookup",
    FindingKind.Sast,
    "Map walked by key, with a lookup for each",
    Severity.Low,
    "for (K k : map.keySet()) { map.get(k) }.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2864",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class KeySetLookupRule() : JavaNodeRule("enhanced_for_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("value") is { } value && J.Name(value) == "keySet" && J.Receiver(value) is { } map && (J.TypeOf(map) is null || J.IsMap(map)) && node.Field("name")?.Text is { } key && node.Field("body")!.Descendants("method_invocation").Any(c => J.Name(c) == "get" && J.Same(J.Receiver(c), map) && J.Arg(c, 0)?.Text == key) ? At(value, "Each round looks the key up again. Use entrySet().") : null;
}
