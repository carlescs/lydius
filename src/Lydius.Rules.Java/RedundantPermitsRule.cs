using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// A <c>sealed</c> type whose subclasses are all in the same file needs no <c>permits</c>.
/// </summary>
[LydiusRule(
    "java/redundant-permits",
    FindingKind.Sast,
    "permits that names what is in the file",
    Severity.Info,
    "A sealed type whose subclasses are all in the same file needs no permits.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6217",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantPermitsRule() : JavaNodeRule("class_declaration", "interface_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault(c => c.Kind == "permits") is { } permits && permits.NamedChildren.SelectMany(c => c.Kind == "type_list" ? c.NamedChildren : [c]).ToList() is { Count: > 0 } types && types.TrueForAll(t => node.Tree.Nodes("class_declaration", "interface_declaration", "record_declaration", "enum_declaration").Any(d => d.Field("name")?.Text == J.Simple(t))) ? At(permits, "All of them are in this file, so the compiler finds them. Remove it.") : null;
}
