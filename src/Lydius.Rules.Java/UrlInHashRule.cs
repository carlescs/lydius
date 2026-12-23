using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>HashMap&lt;URL, …&gt;</c>, <c>Set&lt;URL&gt;</c> and <c>url.equals(…)</c>: each looks the host up in DNS.
/// </summary>
[LydiusRule(
    "java/url-in-hash",
    FindingKind.Sast,
    "URL compared or used as a key",
    Severity.Medium,
    "HashMap<URL, …>, Set<URL> and url.equals(…): each looks the host up in DNS.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2112",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class UrlInHashRule() : JavaNodeRule("generic_type", "method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "generic_type")
        {
            return node.Tree.IsAnyType(node, "java.util.Map", "java.util.HashMap", "java.util.Set", "java.util.HashSet") && node.NamedChildren.Last().NamedChildren.FirstOrDefault() is { } key && node.Tree.IsType(key, "java.net.URL") && node.Parent?.Kind != "object_creation_expression" ? At(node, "Each lookup asks DNS for the host. Use URI.") : null;
        }

        return J.Name(node) is "equals" or "hashCode" && J.Is(J.Receiver(node), "java.net.URL") ? At(node, "This asks DNS for the hosts. Compare URIs.") : null;
    }
}
