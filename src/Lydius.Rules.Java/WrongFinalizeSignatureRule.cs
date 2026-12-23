using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>finalize</c> methods with parameters or a result, and public ones that anyone can call.
/// </summary>
[LydiusRule(
    "java/wrong-finalize-signature",
    FindingKind.Sast,
    "finalize that overrides nothing, or is public",
    Severity.Medium,
    "finalize methods with parameters or a result, and public ones that anyone can call.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1175",
    Group = "Reliability")]
public sealed class WrongFinalizeSignatureRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { Text: "finalize" } name && (J.Parameters(node).Count > 0 || node.Field("type")?.Kind != "void_type" || J.Has(node, "public")) ? At(name, "Write protected void finalize(), or use another name.") : null;
}
