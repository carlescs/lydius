using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>synchronized</c> on a <c>static</c> lock around fields of one object: all objects wait for each other.
/// </summary>
[LydiusRule(
    "java/static-lock-for-instance",
    FindingKind.Sast,
    "Object's own field behind a lock for all",
    Severity.Low,
    "synchronized on a static lock around fields of one object: all objects wait for each other.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9399",
    Group = "Concurrency",
    IsCodeSmell = true)]
public sealed class StaticLockForInstanceRule() : JavaNodeRule("synchronized_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.NamedChildren.FirstOrDefault() is not { } expression || J.Inner(expression) is not { Kind: "identifier" } gate || node.Ancestors().FirstOrDefault(a => a.Kind == "class_declaration") is not { } type)
        {
            return null;
        }

        var fields = J.Members(type).Where(m => m.Kind == "field_declaration").ToList();
        var shared = fields.Where(f => J.Has(f, "static")).Select(f => f.Field("declarator")?.Field("name")?.Text).ToHashSet(StringComparer.Ordinal);
        var own = fields.Where(f => !J.Has(f, "static")).Select(f => f.Field("declarator")?.Field("name")?.Text).ToHashSet(StringComparer.Ordinal);
        var used = node.Field("body")?.Descendants("identifier").Select(i => i.Text).ToHashSet(StringComparer.Ordinal) ?? [];
        return shared.Contains(gate.Text) && used.Overlaps(own!) && !used.Overlaps(shared!) && !node.Field("body")!.Descendants("method_invocation").Any(c => J.Receiver(c) is null) ? At(expression, "All objects wait for each other. Use a lock that is a field of the object.") : null;
    }
}
