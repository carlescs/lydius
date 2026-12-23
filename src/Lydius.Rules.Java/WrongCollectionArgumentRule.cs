using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>contains</c>, <c>remove</c>, <c>indexOf</c>, <c>get</c> and <c>containsKey</c> with a value of another type
/// than the elements: they never find it.
/// </summary>
[LydiusRule(
    "java/wrong-collection-argument",
    FindingKind.Sast,
    "Collection asked for something it cannot hold",
    Severity.Medium,
    "contains, remove, indexOf, get and containsKey with a value of another type than the elements: they never find it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2175",
    Group = "Reliability")]
public sealed class WrongCollectionArgumentRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Name(node) is ("contains" or "remove" or "indexOf" or "lastIndexOf" or "containsKey" or "get" or "containsValue") and var name && J.Args(node) is [{ } value] && J.Receiver(node) is { } receiver && (J.IsCollection(receiver) && name is "contains" or "indexOf" or "lastIndexOf" or "remove" || J.IsMap(receiver))
            && J.TypeOf(receiver) is { Kind: "generic_type" } type && type.NamedChildren.FirstOrDefault(c => c.Kind == "type_arguments")?.NamedChildren.ElementAtOrDefault(name == "containsValue" ? 1 : 0) is { } element && Known(J.Simple(element)) is { } expected && Actual(value) is { } actual && actual != expected && !(name == "remove" && actual == "Integer" && J.IsList(receiver)))
        {
            return At(value, $"The collection holds {expected} values, and this is a {actual}, so it is never found.");
        }

        return null;
    }

    private static string? Known(string type) => type is "String" or "Integer" or "Long" or "Double" or "Character" ? type : null;

    private static string? Actual(JavaNode value)
    {
        if (J.IsString(value))
        {
            return "String";
        }

        return J.Primitive(value) switch { "int" => "Integer", "long" => "Long", "double" => "Double", "char" => "Character", _ => J.IsBoxed(value) ? Known(J.Simple(J.TypeOf(value))) : null };
    }
}
