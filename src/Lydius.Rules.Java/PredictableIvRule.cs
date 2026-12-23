using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>IvParameterSpec</c> and <c>GCMParameterSpec</c> with constant bytes or an array nobody fills.
/// </summary>
[LydiusRule(
    "java/predictable-iv",
    FindingKind.Sast,
    "Fixed initialization vector",
    Severity.High,
    "IvParameterSpec and GCMParameterSpec with constant bytes or an array nobody fills.",
    HelpUri = "https://cwe.mitre.org/data/definitions/329.html",
    Group = "Cryptography")]
public sealed class PredictableIvRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        (J.IsNew(node, "javax.crypto.spec.IvParameterSpec") ? J.Arg(node, 0) : J.IsNew(node, "javax.crypto.spec.GCMParameterSpec") ? J.Arg(node, 1) : null) is { } iv && Bytes.IsConstant(iv) && !Decrypts(node) ? At(node, "The same IV for each message shows which ones are equal, and breaks GCM (CWE-329). Fill it with SecureRandom.") : null;

    private static bool Decrypts(JavaNode node) => J.Method(node) is { } method && method.Text.Contains("DECRYPT_MODE", StringComparison.Ordinal) && !method.Text.Contains("ENCRYPT_MODE", StringComparison.Ordinal);
}
