using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Local <c>StringBuilder</c> and collection variables that only get <c>append</c>, <c>add</c> or <c>put</c>.
/// </summary>
[LydiusRule(
    "java/unused-stringbuilder",
    FindingKind.Sast,
    "Text or collection filled and never read",
    Severity.Low,
    "Local StringBuilder and collection variables that only get append, add or put.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3063",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedStringbuilderRule() : JavaNodeRule("local_variable_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("declarator") is { } declarator && J.IsNew(declarator.Field("value"), "java.lang.StringBuilder", "java.lang.StringBuffer", "java.util.ArrayList", "java.util.HashMap", "java.util.HashSet", "java.util.LinkedList") && declarator.Field("name") is { } name && node.Parent!.Descendants("identifier").Where(i => i.Text == name.Text && !i.Equals(name)).ToList() is { Count: > 0 } uses && uses.TrueForAll(u => u.Parent is { Kind: "method_invocation" } call && u.Equals(J.Receiver(call)) && J.Name(call) is "append" or "add" or "put" or "addAll" or "clear" && Root(call).Parent?.Kind == "expression_statement" && J.Chain(Root(call)).All(c => J.Name(c) is "append" or "add" or "put" or "addAll" or "clear")) ? At(name, $"Nothing reads {name.Text}. Use it, or remove it.") : null;

    private static JavaNode Root(JavaNode call)
    {
        while (call.Parent is { Kind: "method_invocation" } outer && call.Equals(J.Receiver(outer)))
        {
            call = outer;
        }

        return call;
    }
}
