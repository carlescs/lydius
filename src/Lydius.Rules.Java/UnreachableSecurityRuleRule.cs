using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Spring Security matchers after one that covers them: <c>/**</c> or <c>/admin/**</c> before <c>/admin/login</c>.
/// Only the first match counts.
/// </summary>
[LydiusRule(
    "java/unreachable-security-rule",
    FindingKind.Sast,
    "URL rule that an earlier one hides",
    Severity.High,
    "Spring Security matchers after one that covers them: /** or /admin/** before /admin/login. Only the first match counts.",
    HelpUri = "https://cwe.mitre.org/data/definitions/285.html",
    Group = "Authentication")]
public sealed class UnreachableSecurityRuleRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Name(node) is not ("antMatchers" or "requestMatchers" or "mvcMatchers") || J.Args(node).Select(J.Text).ToList() is not { Count: > 0 } own || own.Contains(null))
        {
            return null;
        }

        foreach (var before in J.Chain(node).Skip(1).Where(c => J.Name(c) == J.Name(node)))
        {
            foreach (var pattern in J.Args(before).Select(J.Text))
            {
                if (pattern is not null && pattern.EndsWith("/**", StringComparison.Ordinal) && own.Find(o => o != pattern && o!.StartsWith(pattern[..^2], StringComparison.Ordinal) || o == pattern[..^3] && o.Length > 0) is { } hidden)
                {
                    return At(node, $"{pattern} comes first and covers {hidden}, so this never counts. Put this one before it.");
                }
            }
        }

        return null;
    }
}
