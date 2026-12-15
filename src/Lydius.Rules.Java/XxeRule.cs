using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// XML parsers created with their defaults, which read external entities and DTDs (XXE): <c>DocumentBuilderFactory</c>,
/// <c>SAXParserFactory</c>, <c>XMLInputFactory</c>, <c>TransformerFactory</c>, <c>SchemaFactory</c>,
/// <c>XMLReaderFactory</c>, dom4j's <c>SAXReader</c> and JDOM's <c>SAXBuilder</c>. A factory is hardened when the
/// same method (or, for one stored in a field, the same class) turns DTDs or external entities off, or sets its own
/// entity resolver:
/// <c>disallow-doctype-decl</c>, <c>external-general-entities</c>, <c>XMLConstants.ACCESS_EXTERNAL_DTD</c>,
/// <c>FEATURE_SECURE_PROCESSING</c>, <c>SUPPORT_DTD</c> or <c>IS_SUPPORTING_EXTERNAL_ENTITIES</c>.
/// </summary>
[LydiusRule(
    "java/xxe",
    FindingKind.Sast,
    "XML external entities",
    Severity.High,
    "XML parsers and factories created without turning DTDs or external entities off.",
    HelpUri = "https://cwe.mitre.org/data/definitions/611.html",
    Group = "Injection")]
public sealed class XxeRule : IJavaRule
{
    private static readonly (string Type, string[] Methods)[] Factories =
    [
        ("javax.xml.parsers.DocumentBuilderFactory", ["newInstance", "newDefaultInstance", "newNSInstance", "newDefaultNSInstance"]),
        ("javax.xml.parsers.SAXParserFactory", ["newInstance", "newDefaultInstance", "newNSInstance", "newDefaultNSInstance"]),
        ("javax.xml.stream.XMLInputFactory", ["newInstance", "newFactory", "newDefaultFactory"]),
        ("javax.xml.transform.TransformerFactory", ["newInstance", "newDefaultInstance"]),
        ("javax.xml.validation.SchemaFactory", ["newInstance", "newDefaultInstance"]),
        ("org.xml.sax.helpers.XMLReaderFactory", ["createXMLReader"]),
    ];

    private static readonly string[] Constructed = ["org.dom4j.io.SAXReader", "org.jdom2.input.SAXBuilder", "org.jdom.input.SAXBuilder"];

    private static readonly string[] Hardening =
    [
        "disallow-doctype-decl", "external-general-entities", "external-parameter-entities", "load-external-dtd", "ACCESS_EXTERNAL_DTD",
        "ACCESS_EXTERNAL_SCHEMA", "ACCESS_EXTERNAL_STYLESHEET", "FEATURE_SECURE_PROCESSING", "SUPPORT_DTD", "IS_SUPPORTING_EXTERNAL_ENTITIES",
        "javax.xml.stream.supportDTD", "javax.xml.stream.isSupportingExternalEntities", "http://javax.xml.XMLConstants/feature/secure-processing",
    ];

    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Root.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            var parser = node.Kind switch
            {
                "method_invocation" => Factory(tree, node),
                "object_creation_expression" => Constructed.FirstOrDefault(type => tree.IsType(node.Field("type"), type)),
                _ => null,
            };
            if (parser is null || IsHardened(node))
            {
                continue;
            }

            var simple = parser[(parser.LastIndexOf('.') + 1)..];
            yield return new JavaRuleMatch(
                node,
                $"This {simple} keeps its defaults, which resolve external entities and DTDs, so a crafted document can read local files or reach internal hosts (CWE-611). Turn DTDs off: setFeature(\"http://apache.org/xml/features/disallow-doctype-decl\", true), or set XMLConstants.ACCESS_EXTERNAL_DTD and ACCESS_EXTERNAL_SCHEMA to \"\".");
        }
    }

    private static string? Factory(JavaSyntaxTree tree, JavaNode call)
    {
        var method = JavaSyntaxTree.MethodName(call);
        var receiver = JavaSyntaxTree.Receiver(call);
        foreach (var (type, methods) in Factories)
        {
            if (methods.Contains(method) && tree.IsType(receiver, type))
            {
                return type;
            }
        }

        return null;
    }

    /// <summary>Whether the method creating the parser (or, when it lands in a field, its class) turns DTDs or external entities off.</summary>
    private static bool IsHardened(JavaNode creation)
    {
        var method = Code.EnclosingMethod(creation);
        if (method is not null && HardensIn(method))
        {
            return true;
        }

        return (method is null || IsStoredInField(creation, method)) && Code.EnclosingType(creation) is { } type && HardensIn(type);
    }

    /// <summary>A creation assigned to a name that the method does not declare: a field.</summary>
    private static bool IsStoredInField(JavaNode creation, JavaNode method) =>
        creation.Parent is { Kind: "assignment_expression" } assignment && assignment.Field("left") is { } left && Code.AssignedName(left) is { } name
        && (left.Kind == "field_access" || !method.Descendants("variable_declarator").Any(d => d.Field("name")?.Text == name)
            && !method.Descendants("formal_parameter").Any(p => p.Field("name")?.Text == name));

    private static bool HardensIn(JavaNode scope) =>
        scope.Descendants("method_invocation").Any(c =>
            JavaSyntaxTree.MethodName(c) == "setEntityResolver"
            || JavaSyntaxTree.MethodName(c) is "setFeature" or "setProperty" or "setAttribute" or "setExpandEntityReferences"
            && JavaSyntaxTree.Arguments(c) is [var first, ..]
            && (Hardens(first) || first.Kind == "identifier" && Code.Values(first).Any(Hardens)
                || JavaSyntaxTree.MethodName(c) == "setExpandEntityReferences" && first.Text == "false"));

    private static bool Hardens(JavaNode argument) => Hardening.Any(h => argument.Text.Contains(h, StringComparison.Ordinal));
}
