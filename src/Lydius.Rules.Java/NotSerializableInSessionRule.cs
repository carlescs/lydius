using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>session.setAttribute</c> with a new object of a class of the same file that is not <c>Serializable</c>.
/// </summary>
[LydiusRule(
    "java/not-serializable-in-session",
    FindingKind.Sast,
    "Object in the session that cannot be saved",
    Severity.Medium,
    "session.setAttribute with a new object of a class of the same file that is not Serializable.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2441",
    Group = "Reliability")]
public sealed class NotSerializableInSessionRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "setAttribute" && J.Args(node) is [_, { } value] && J.Is(J.Receiver(node), "javax.servlet.http.HttpSession", "jakarta.servlet.http.HttpSession") && J.Simple(J.TypeOf(value)) is { Length: > 0 } name && node.Tree.Nodes("class_declaration").FirstOrDefault(c => c.Field("name")?.Text == name) is { } type && J.Superclass(type) is null && !J.Implements(type, "java.io.Serializable") ? At(value, $"The session cannot be saved with this in it. Make {name} Serializable.") : null;
}
