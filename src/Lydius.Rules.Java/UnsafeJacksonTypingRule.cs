using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>enableDefaultTyping()</c> and <c>@JsonTypeInfo(use = Id.CLASS)</c>: the sender picks the class to create.
/// </summary>
[LydiusRule(
    "java/unsafe-jackson-typing",
    FindingKind.Sast,
    "Jackson takes the type from the JSON",
    Severity.High,
    "enableDefaultTyping() and @JsonTypeInfo(use = Id.CLASS): the sender picks the class to create.",
    HelpUri = "https://cwe.mitre.org/data/definitions/502.html",
    Group = "Deserialization")]
public sealed class UnsafeJacksonTypingRule() : JavaNodeRule("method_invocation", "annotation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "method_invocation")
        {
            return J.Name(node) is "enableDefaultTyping" or "enableDefaultTypingAsProperty" || J.Name(node) is "activateDefaultTyping" && J.Arg(node, 0)?.Text.Contains("LaissezFaire", StringComparison.Ordinal) == true ? At(node, "The sender picks the class to create, which can run code (CWE-502). Use activateDefaultTyping with a validator of allowed types.") : null;
        }

        return J.AnnotationName(node) == "JsonTypeInfo" && J.Element(node, "use")?.Text is { } use && (use.EndsWith("Id.CLASS", StringComparison.Ordinal) || use.EndsWith("Id.MINIMAL_CLASS", StringComparison.Ordinal) || use == "CLASS") ? At(node, "The sender picks the class to create, which can run code (CWE-502). Use Id.NAME with @JsonSubTypes.") : null;
    }
}
