using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new SecureRandom("…".getBytes())</c> and <c>setSeed</c> with a constant or the clock: the numbers can be
/// computed.
/// </summary>
[LydiusRule(
    "java/predictable-seed",
    FindingKind.Sast,
    "SecureRandom with a predictable seed",
    Severity.High,
    "new SecureRandom(\"…\".getBytes()) and setSeed with a constant or the clock: the numbers can be computed.",
    HelpUri = "https://cwe.mitre.org/data/definitions/337.html",
    Group = "Cryptography")]
public sealed class PredictableSeedRule() : JavaNodeRule("object_creation_expression", "method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        var seed = J.IsNew(node, "java.security.SecureRandom") || J.Name(node) == "setSeed" && J.Is(J.Receiver(node), "java.security.SecureRandom") ? J.Arg(node, 0) : null;
        if (seed is null || node.Kind == "method_invocation" && J.VariableOf(J.Receiver(node))?.Value is { } made && J.IsNew(made, "java.security.SecureRandom") && J.Args(made).Count == 0 && UsedBefore(node, J.Receiver(node)!.Text))
        {
            return null;
        }

        return Bytes.IsConstant(seed) || J.IsStaticCall(seed, "java.lang.System", "currentTimeMillis", "nanoTime") ? At(node, "Whoever knows the seed knows the numbers (CWE-337). Create it without one.") : null;
    }

    private static bool UsedBefore(JavaNode call, string name) => J.Method(call) is { } method && method.Descendants("method_invocation").Any(c => c.StartIndex < call.StartIndex && J.Receiver(c)?.Text == name && J.Name(c).StartsWith("next", StringComparison.Ordinal));
}
