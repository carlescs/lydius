using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// TLS without certificate or host name checks, which lets anyone on the network read and change the traffic:
/// trust managers whose <c>checkServerTrusted</c> does nothing, host name verifiers that accept every host (a
/// <c>verify(String, SSLSession)</c> or a two-parameter lambda returning <c>true</c> where a verifier is expected),
/// Apache HttpClient's <c>NoopHostnameVerifier</c>, <c>ALLOW_ALL_HOSTNAME_VERIFIER</c> and <c>TrustAllStrategy</c>,
/// and Netty's <c>InsecureTrustManagerFactory</c>.
/// </summary>
[LydiusRule(
    "java/tls-validation-disabled",
    FindingKind.Sast,
    "TLS validation disabled",
    Severity.High,
    "Trust managers that accept every certificate, host name verifiers that accept every host, NoopHostnameVerifier and InsecureTrustManagerFactory.",
    HelpUri = "https://cwe.mitre.org/data/definitions/295.html",
    Group = "Cryptography")]
public sealed class TlsValidationDisabledRule : IJavaRule
{
    private static readonly string[] AcceptAllTypes =
    [
        "org.apache.http.conn.ssl.NoopHostnameVerifier", "org.apache.hc.client5.http.ssl.NoopHostnameVerifier",
        "org.apache.http.conn.ssl.AllowAllHostnameVerifier", "org.apache.http.conn.ssl.TrustAllStrategy",
        "org.apache.hc.client5.http.ssl.TrustAllStrategy", "io.netty.handler.ssl.util.InsecureTrustManagerFactory",
    ];

    private static readonly HashSet<string> VerifierSetters = new(StringComparer.Ordinal)
    {
        "setHostnameVerifier", "setDefaultHostnameVerifier", "hostnameVerifier", "setSSLHostnameVerifier",
    };

    private const string Advice = "Keep the default checks; to trust a private CA, load it into a KeyStore and build the TrustManagerFactory from it.";

    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Root.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            switch (node.Kind)
            {
                case "method_declaration" when node.Field("name")?.Text == "checkServerTrusted" && node.Field("body") is { } body && IsEmpty(body):
                    yield return new JavaRuleMatch(
                        node.Field("name")!,
                        $"This checkServerTrusted accepts every certificate, so anyone on the network can pose as the server (CWE-295). {Advice}",
                        SnippetNode: node);
                    break;

                case "method_declaration" when node.Field("name")?.Text == "verify" && node.Field("parameters") is { } parameters
                    && parameters.NamedChildren.Count(p => p.Kind == "formal_parameter") == 2
                    && tree.IsType(parameters.NamedChildren.Last(p => p.Kind == "formal_parameter").Field("type"), "javax.net.ssl.SSLSession")
                    && node.Field("body") is { } verifyBody && ReturnsTrue(verifyBody):
                    yield return new JavaRuleMatch(
                        node.Field("name")!,
                        $"This HostnameVerifier accepts every host name, so a certificate for any site is taken for this one (CWE-295). {Advice}",
                        SnippetNode: node);
                    break;

                case "lambda_expression" when IsVerifierContext(tree, node) && Parameters(node) == 2 && node.Field("body") is { } lambdaBody && ReturnsTrue(lambdaBody):
                    yield return new JavaRuleMatch(
                        node,
                        $"This host name verifier accepts every host name, so a certificate for any site is taken for this one (CWE-295). {Advice}");
                    break;

                case "object_creation_expression" when AcceptAll(tree, node.Field("type")) is { } type:
                    yield return new JavaRuleMatch(node, $"{type} turns certificate or host name checks off (CWE-295). {Advice}");
                    break;

                case "field_access" when node.Field("field")?.Text is "INSTANCE" or "ALLOW_ALL_HOSTNAME_VERIFIER" && node.Parent?.Kind != "field_access"
                    && (AcceptAll(tree, node.Field("object")) is not null || node.Field("field")!.Text == "ALLOW_ALL_HOSTNAME_VERIFIER"):
                    yield return new JavaRuleMatch(node, $"{node.Text} turns certificate or host name checks off (CWE-295). {Advice}");
                    break;
            }
        }
    }

    private static string? AcceptAll(JavaSyntaxTree tree, JavaNode? type) =>
        AcceptAllTypes.FirstOrDefault(t => tree.IsType(type, t)) is { } found ? found[(found.LastIndexOf('.') + 1)..] : null;

    /// <summary>A block with no statements; comments do not count, since the method still accepts everything.</summary>
    private static bool IsEmpty(JavaNode block) => block.NamedChildren.All(c => c.Kind is "line_comment" or "block_comment");

    /// <summary><c>true</c>, or a block whose only statement is <c>return true;</c>.</summary>
    private static bool ReturnsTrue(JavaNode body) => body.Kind switch
    {
        "true" => true,
        "block" => body.NamedChildren.Where(c => c.Kind is not ("line_comment" or "block_comment")).ToList() is [{ Kind: "return_statement" } statement]
            && statement.NamedChildren.FirstOrDefault() is { Kind: "true" },
        _ => false,
    };

    private static int Parameters(JavaNode lambda) => lambda.Field("parameters") switch
    {
        { Kind: "identifier" } => 1,
        { } parameters => parameters.NamedChildren.Count(p => p.Kind is "identifier" or "formal_parameter"),
        null => 0,
    };

    /// <summary>A lambda passed to a verifier setter, or stored in a <c>HostnameVerifier</c>.</summary>
    private static bool IsVerifierContext(JavaSyntaxTree tree, JavaNode lambda)
    {
        var parent = lambda.Parent;
        if (parent?.Kind == "argument_list" && parent.Parent is { Kind: "method_invocation" } call)
        {
            return JavaSyntaxTree.MethodName(call) is { } method && VerifierSetters.Contains(method);
        }

        if (parent?.Kind == "variable_declarator" && parent.Parent is { Kind: "local_variable_declaration" or "field_declaration" } declaration)
        {
            return tree.IsType(declaration.Field("type"), "javax.net.ssl.HostnameVerifier");
        }

        return false;
    }
}
