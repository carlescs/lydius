using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Two equal objects then have different hash codes, so sets and maps do not find them.
/// </summary>
[LydiusRule(
    "java/hash-of-uncompared-field",
    FindingKind.Sast,
    "hashCode uses a field that equals does not",
    Severity.High,
    "Two equal objects then have different hash codes, so sets and maps do not find them.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9362",
    Group = "Reliability")]
public sealed class HashOfUncomparedFieldRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Field("name")?.Text != "hashCode" || J.Parameters(node).Count > 0 || J.Owner(node) is not { } type || J.MethodNamed(type, "equals", 1) is not { } equals || node.Field("body") is not { } body || equals.Field("body") is not { } compared)
        {
            return null;
        }

        var fields = J.Members(type).Where(m => m.Kind == "field_declaration" && !J.Has(m, "static")).Select(m => m.Field("declarator")?.Field("name")?.Text).OfType<string>().ToList();
        var hashed = body.Descendants("identifier").Select(i => i.Text).ToHashSet(StringComparer.Ordinal);
        var used = compared.Descendants("identifier").Select(i => i.Text).ToHashSet(StringComparer.Ordinal);
        return fields.Exists(used.Contains) && !compared.Descendants("method_invocation").Any(c => J.Name(c) is var name && (name == "hashCode" || name.StartsWith("get", StringComparison.Ordinal) && name != "getClass" || J.Receiver(c)?.Kind is "super" || J.Receiver(c) is null || J.Name(c) == "canEqual"))
            && fields.Find(f => hashed.Contains(f) && !used.Contains(f)) is { } extra ? At(node.Field("name")!, $"equals does not look at {extra}, so equal objects get different hash codes. Remove it here, or compare it there.") : null;
    }
}
