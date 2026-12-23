using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes that extend <c>Thread</c> without a <c>run</c> method, and <c>new Thread()</c> without one: <c>start()</c>
/// does nothing.
/// </summary>
[LydiusRule(
    "java/thread-without-run",
    FindingKind.Sast,
    "Thread that does nothing",
    Severity.Medium,
    "Classes that extend Thread without a run method, and new Thread() without one: start() does nothing.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2134",
    Group = "Reliability")]
public sealed class ThreadWithoutRunRule() : JavaNodeRule("class_declaration", "object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "class_declaration")
        {
            return J.Superclass(node) is { } parent && node.Tree.IsType(parent, "java.lang.Thread") && J.MethodNamed(node, "run", 0) is null && !J.Members(node).Any(m => m.Kind == "constructor_declaration" && m.Descendants("explicit_constructor_invocation").Any()) ? At(node.Field("name")!, "Starting this thread does nothing. Override run().") : null;
        }

        return J.IsNew(node, "java.lang.Thread") && J.Args(node).Count == 0 && !node.NamedChildren.Any(c => c.Kind == "class_body") ? At(node, "Starting this thread does nothing. Give it a Runnable.") : null;
    }
}
