using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new String("a")</c>, <c>new Integer(1)</c>, <c>new Boolean(true)</c>, and <c>Integer.valueOf("1")</c> given to
/// an <c>int</c>.
/// </summary>
[LydiusRule(
    "java/needless-constructor",
    FindingKind.Sast,
    "Object made for a value that exists",
    Severity.Low,
    "new String(\"a\"), new Integer(1), new Boolean(true), and Integer.valueOf(\"1\") given to an int.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2129",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class NeedlessConstructorRule() : JavaNodeRule("object_creation_expression", "method_invocation", "variable_declarator")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "object_creation_expression")
        {
            if (J.IsNew(node, "java.lang.String") && (J.Args(node).Count == 0 || J.Args(node) is [{ } text] && J.IsString(text)) || J.IsNew(node, "java.lang.Integer", "java.lang.Long", "java.lang.Double", "java.lang.Float", "java.lang.Boolean", "java.lang.Character", "java.lang.Short", "java.lang.Byte"))
            {
                return At(node, J.Simple(node.Field("type")) == "String" ? "Use the text itself." : "This always makes a new object, and Java will remove it. Use valueOf.");
            }

            return null;
        }

        return node.Kind == "variable_declarator" && node.Parent?.Field("type")?.Text is ("int" or "long" or "double" or "boolean") && node.Field("value") is { } value && J.Name(value) == "valueOf" && J.Receiver(value)?.Text is ("Integer" or "Long" or "Double" or "Boolean") and var type && J.IsString(J.Arg(value, 0)) ? At(value, $"This boxes the number for nothing. Use {type}.parse….") : null;
    }
}
