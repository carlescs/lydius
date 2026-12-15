using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Deserializers that build any class the data names, so a crafted payload runs code through gadget chains:
/// <c>readObject</c>/<c>readUnshared</c> on an <c>ObjectInputStream</c> opened in the same method without an
/// <c>ObjectInputFilter</c> (a stream received as a parameter is a class's own <c>readObject</c> hook, whose caller
/// opened it), <c>XMLDecoder.readObject</c>, XStream's <c>fromXML</c> in a file that never limits the types
/// (<c>allowTypes</c>, <c>addPermission</c>, <c>setupDefaultSecurity</c>), Jackson's <c>enableDefaultTyping</c> and
/// SnakeYAML's <c>new Yaml()</c> (before 2.0 it builds any class) followed by <c>load</c>.
/// </summary>
[LydiusRule(
    "java/unsafe-deserialization",
    FindingKind.Sast,
    "Unsafe deserialization",
    Severity.High,
    "ObjectInputStream without a filter, XMLDecoder, XStream without type limits, Jackson default typing and SnakeYAML's default constructor.",
    HelpUri = "https://cwe.mitre.org/data/definitions/502.html",
    Group = "Injection")]
public sealed class UnsafeDeserializationRule : IJavaRule
{
    private static readonly string[] XStreamLimits = ["allowTypes", "allowTypesByWildcard", "allowTypesByRegExp", "allowTypeHierarchy", "addPermission", "setupDefaultSecurity"];

    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var xstreamLimited = tree.Root.Descendants("method_invocation").Any(c => JavaSyntaxTree.MethodName(c) is { } m && XStreamLimits.Contains(m));
        foreach (var call in tree.Root.Descendants("method_invocation"))
        {
            ct.ThrowIfCancellationRequested();
            var method = JavaSyntaxTree.MethodName(call);
            var receiver = JavaSyntaxTree.Receiver(call);
            if (receiver is null)
            {
                continue;
            }

            if (method is "readObject" or "readUnshared" && Holds(tree, receiver, "java.io.ObjectInputStream") && !Filtered(call, receiver))
            {
                yield return new JavaRuleMatch(
                    call,
                    $"ObjectInputStream.{method} builds any serializable class the stream names, so crafted data can run code through gadget chains (CWE-502). Set an ObjectInputFilter that allows only the expected classes, or use a data format such as JSON without polymorphic typing.");
            }
            else if (method == "readObject" && Holds(tree, receiver, "java.beans.XMLDecoder"))
            {
                yield return new JavaRuleMatch(
                    call,
                    "XMLDecoder runs the method calls written in the XML, so a crafted document runs code (CWE-502). Never decode XML you did not write; use JAXB or Jackson instead.");
            }
            else if (method == "fromXML" && !xstreamLimited && Holds(tree, receiver, "com.thoughtworks.xstream.XStream"))
            {
                yield return new JavaRuleMatch(
                    call,
                    "XStream.fromXML builds the classes the XML names, and this file never limits them, so crafted XML can run code (CWE-502). Call xstream.allowTypes(…) or addPermission(…) with only the expected types.");
            }
            else if (method is "enableDefaultTyping" or "enableDefaultTypingAsProperty" && Holds(tree, receiver, "com.fasterxml.jackson.databind.ObjectMapper"))
            {
                yield return new JavaRuleMatch(
                    call,
                    $"ObjectMapper.{method} lets the JSON name the class to build, so crafted data can run code through gadget classes (CWE-502). Use activateDefaultTyping with a PolymorphicTypeValidator that allows only your types, or no default typing.");
            }
            else if (method is "load" or "loadAll" or "loadAs" && IsDefaultYaml(tree, receiver))
            {
                yield return new JavaRuleMatch(
                    call,
                    $"Yaml.{method} with the default constructor builds any class the document tags (!!javax.script…) in SnakeYAML before 2.0, so crafted YAML can run code (CWE-502). Use new Yaml(new SafeConstructor(new LoaderOptions())).");
            }
        }
    }

    /// <summary>Whether the receiver is a <c>new T(…)</c>, or a variable or field given one.</summary>
    private static bool Holds(JavaSyntaxTree tree, JavaNode receiver, string type)
    {
        receiver = JavaSyntaxTree.Unwrap(receiver);
        return receiver.Kind switch
        {
            "object_creation_expression" => tree.IsType(receiver.Field("type"), type),
            "identifier" => Code.Values(receiver).Any(v => JavaSyntaxTree.Unwrap(v) is { Kind: "object_creation_expression" } created && tree.IsType(created.Field("type"), type)),
            _ => false,
        };
    }

    /// <summary>An <c>ObjectInputFilter</c> set on the stream in the same method.</summary>
    private static bool Filtered(JavaNode call, JavaNode receiver) =>
        Code.EnclosingMethod(call) is { } method
        && method.Descendants("method_invocation").Any(c => JavaSyntaxTree.MethodName(c) == "setObjectInputFilter"
            && (JavaSyntaxTree.Receiver(c)?.Text == receiver.Text || JavaSyntaxTree.Arguments(c).Any(a => a.Text == receiver.Text)));

    /// <summary><c>new Yaml()</c>, or a variable holding one, without a constructor argument.</summary>
    private static bool IsDefaultYaml(JavaSyntaxTree tree, JavaNode receiver)
    {
        receiver = JavaSyntaxTree.Unwrap(receiver);
        var creation = receiver.Kind switch
        {
            "object_creation_expression" => receiver,
            "identifier" => Code.Values(receiver).FirstOrDefault(v => v.Kind == "object_creation_expression"),
            _ => null,
        };
        return creation is not null && tree.IsType(creation.Field("type"), "org.yaml.snakeyaml.Yaml") && JavaSyntaxTree.Arguments(creation).Count == 0;
    }
}
