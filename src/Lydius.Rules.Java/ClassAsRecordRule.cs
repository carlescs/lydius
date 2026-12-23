using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Final classes with only private final fields, one constructor that sets them all, and getters.
/// </summary>
[LydiusRule(
    "java/class-as-record",
    FindingKind.Sast,
    "Class that could be a record",
    Severity.Info,
    "Final classes with only private final fields, one constructor that sets them all, and getters.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6206",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ClassAsRecordRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (!J.Has(node, "final") || J.Superclass(node) is not null || J.Annotations(node).Any())
        {
            return null;
        }

        var members = J.Members(node).Where(m => !J.IsComment(m)).ToList();
        var fields = members.Where(m => m.Kind == "field_declaration" && !J.Has(m, "static")).ToList();
        return fields.Count > 0 && fields.TrueForAll(f => J.Has(f, "private") && J.Has(f, "final") && f.Field("declarator")?.Field("value") is null)
            && members.Where(m => m.Kind == "constructor_declaration").ToList() is [{ } only] && J.Parameters(only).Count == fields.Count
            && members.Where(m => m.Kind == "method_declaration" && !J.Has(m, "static")).ToList() is { Count: > 0 } methods && methods.TrueForAll(m => m.Field("name")!.Text is "equals" or "hashCode" or "toString" || IsGetter(m)) && methods.Exists(IsGetter)
            ? At(node.Field("name")!, "A record says all of this in one line (Java 16).") : null;
    }

    private static bool IsGetter(JavaNode method) => J.Parameters(method).Count == 0 && J.Only(method.Field("body")) is { Kind: "return_statement" } only && only.NamedChildren.FirstOrDefault()?.Kind is "identifier" or "field_access";
}
