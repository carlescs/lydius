using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Streams, readers and JDBC objects closed in <c>finally</c>, or by a plain <c>close()</c> at the end, instead of
/// try-with-resources; and ones that are never closed.
/// </summary>
[LydiusRule(
    "java/undisposed-local",
    FindingKind.Sast,
    "Resource that is not closed when something throws",
    Severity.Low,
    "Streams, readers and JDBC objects closed in finally, or by a plain close() at the end, instead of try-with-resources; and ones that are never closed.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2093",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class UndisposedLocalRule() : JavaNodeRule("local_variable_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Field("declarator") is not { } declarator || declarator.Field("value") is not { Kind: "object_creation_expression" or "method_invocation" } value || declarator.Field("name") is not { } name || node.Parent is not { } scope
            || !(node.Tree.IsAnyType(node.Field("type"), Types) || J.IsNew(value, Types)) || value.Kind == "method_invocation" && J.Name(value) is not ("getConnection" or "prepareStatement" or "createStatement" or "executeQuery" or "newInputStream" or "newOutputStream" or "newBufferedReader" or "newBufferedWriter" or "openStream"))
        {
            return null;
        }

        var uses = scope.Descendants("identifier").Where(i => i.Text == name.Text && !i.Equals(name)).ToList();
        var closes = uses.Exists(u => u.Parent is { Kind: "method_invocation" } call && u.Equals(J.Receiver(call)) && J.Name(call) is "close" or "closeQuietly");
        var isPassedOn = uses.Exists(u => u.Parent?.Kind is "argument_list" or "return_statement" or "assignment_expression" or "variable_declarator" or "resource_specification" or "resource" or "array_initializer" or "ternary_expression" or "cast_expression" or "lambda_expression" or "method_reference") || J.Annotation(node, "Cleanup") is not null
            || uses.Exists(u => u.Parent is { Kind: "method_invocation", Parent.Kind: "return_statement" } call && J.Name(call) is "executeQuery" or "getResultSet" or "getInputStream" or "getOutputStream");
        if (isPassedOn)
        {
            return null;
        }

        return At(name, closes ? $"An exception before close() leaves {name.Text} open. Use try-with-resources." : $"Nothing closes {name.Text}. Use try-with-resources.");
    }

    private static readonly string[] Types = ["java.io.FileInputStream", "java.io.FileOutputStream", "java.io.FileReader", "java.io.FileWriter", "java.io.BufferedReader", "java.io.BufferedWriter", "java.io.InputStream", "java.io.OutputStream", "java.io.RandomAccessFile", "java.util.zip.ZipFile", "java.sql.Connection", "java.sql.Statement", "java.sql.PreparedStatement", "java.net.Socket", "java.net.ServerSocket", "java.util.stream.Stream"];
}
