using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>writeObject</c>, <c>readObject</c>, <c>readObjectNoData</c>, <c>writeReplace</c> and <c>readResolve</c> with
/// another signature than the one Java looks for.
/// </summary>
[LydiusRule(
    "java/wrong-serialization-signature",
    FindingKind.Sast,
    "Serialization method that is never called",
    Severity.Medium,
    "writeObject, readObject, readObjectNoData, writeReplace and readResolve with another signature than the one Java looks for.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2061",
    Group = "Reliability")]
public sealed class WrongSerializationSignatureRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Field("name") is not { } name || J.Owner(node) is not { } type || !J.Implements(type, "java.io.Serializable") && !J.Implements(type, "java.io.Externalizable"))
        {
            return null;
        }

        var parameters = J.Parameters(node);
        var isWrong = name.Text switch
        {
            "writeObject" => parameters is [{ } stream] && J.Simple(stream.Field("type")) == "ObjectOutputStream" && !IsPrivateVoid(node),
            "readObject" => parameters is [{ } stream] && J.Simple(stream.Field("type")) == "ObjectInputStream" && !IsPrivateVoid(node),
            "readObjectNoData" => parameters.Count == 0 && !IsPrivateVoid(node),
            "writeReplace" or "readResolve" => parameters.Count == 0 && (J.Simple(node.Field("type")) != "Object" || J.Has(node, "static")),
            _ => false,
        };
        return isWrong ? At(name, "Java looks for another signature and never calls this. See the documentation of Serializable.") : null;
    }

    private static bool IsPrivateVoid(JavaNode method) => J.Has(method, "private") && !J.Has(method, "static") && method.Field("type")?.Kind == "void_type";
}
