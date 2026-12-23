using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>MessageDigest</c>, <c>Mac</c> and <c>Cipher</c> objects in static fields: two threads mix up their data.
/// </summary>
[LydiusRule(
    "java/message-digest-field",
    FindingKind.Sast,
    "MessageDigest kept in a field",
    Severity.High,
    "MessageDigest, Mac and Cipher objects in static fields: two threads mix up their data.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9428",
    Group = "Reliability")]
public sealed class MessageDigestFieldRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "static") && node.Tree.IsAnyType(node.Field("type"), "java.security.MessageDigest", "javax.crypto.Mac", "javax.crypto.Cipher", "java.security.Signature") ? At(node, "Two threads that use this at once mix up their data. Create one for each use.") : null;
}
