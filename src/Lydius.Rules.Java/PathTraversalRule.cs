using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Files opened, written, listed or deleted with a path built from request data (see <see cref="RequestData"/>):
/// <c>FileInputStream</c>, <c>FileOutputStream</c>, <c>FileReader</c>, <c>FileWriter</c>, <c>RandomAccessFile</c>,
/// <c>ZipFile</c>, Spring's <c>FileSystemResource</c>, the <c>java.nio.file.Files</c> methods, and <c>File</c>'s
/// <c>delete</c>, <c>renameTo</c>, <c>mkdirs</c>… The path is followed through <c>new File(dir, name)</c>,
/// <c>Paths.get</c> and <c>resolve</c>. Not reported: a method that normalizes the path (<c>normalize</c>,
/// <c>getCanonicalPath</c>, <c>toRealPath</c>) and checks it with <c>startsWith</c>, or rejects <c>..</c> or checks
/// the name with <c>matches</c>; and values passed through other calls (<c>FilenameUtils.getName</c>,
/// <c>getFileName()</c>).
/// </summary>
[LydiusRule(
    "java/path-traversal",
    FindingKind.Sast,
    "Path traversal",
    Severity.High,
    "Files opened, written or deleted with a path built from request data (servlet parameters, Spring and JAX-RS parameters).",
    HelpUri = "https://cwe.mitre.org/data/definitions/22.html",
    Group = "Injection")]
public sealed class PathTraversalRule : IJavaRule
{
    private static readonly string[] FileConstructors =
    [
        "java.io.FileInputStream", "java.io.FileOutputStream", "java.io.FileReader", "java.io.FileWriter", "java.io.RandomAccessFile",
        "java.util.zip.ZipFile", "java.util.jar.JarFile", "org.springframework.core.io.FileSystemResource",
    ];

    private static readonly HashSet<string> FilesMethods = new(StringComparer.Ordinal)
    {
        "readAllBytes", "readAllLines", "readString", "lines", "newInputStream", "newOutputStream", "newBufferedReader",
        "newBufferedWriter", "newByteChannel", "write", "writeString", "delete", "deleteIfExists", "copy", "move",
        "createFile", "createDirectory", "createDirectories", "list", "walk", "newDirectoryStream",
    };

    private static readonly HashSet<string> FileMethods = new(StringComparer.Ordinal)
    {
        "delete", "deleteOnExit", "renameTo", "mkdir", "mkdirs", "createNewFile", "listFiles", "setWritable", "setExecutable",
    };

    private static readonly HashSet<string> Normalizers = new(StringComparer.Ordinal)
    {
        "normalize", "getCanonicalPath", "getCanonicalFile", "toRealPath",
    };

    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Root.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            if (Sink(tree, node) is not var (name, paths) || !paths.Any(RequestData.Contains) || IsChecked(node))
            {
                continue;
            }

            yield return new JavaRuleMatch(
                node,
                $"The path given to {name} comes from the request (CWE-22): '../' in the value reaches files outside the intended folder. Normalize the path and check that it stays under the base folder (startsWith), or keep only its file name (getFileName()).");
        }
    }

    /// <summary>The file operation the node is, and the expressions holding its path.</summary>
    private static (string Name, IEnumerable<JavaNode> Paths)? Sink(JavaSyntaxTree tree, JavaNode node)
    {
        if (node.Kind == "object_creation_expression")
        {
            var type = node.Field("type");
            return tree.IsAnyType(type, FileConstructors) && JavaSyntaxTree.Arguments(node) is [var path, ..]
                ? ($"new {JavaSyntaxTree.TypeName(type!)}", [path])
                : null;
        }

        if (JavaSyntaxTree.MethodName(node) is not { } method || JavaSyntaxTree.Receiver(node) is not { } receiver)
        {
            return null;
        }

        if (FilesMethods.Contains(method) && tree.IsType(receiver, "java.nio.file.Files"))
        {
            return ($"Files.{method}", JavaSyntaxTree.Arguments(node).Take(2));
        }

        return FileMethods.Contains(method) && IsFile(tree, receiver) ? ($"File.{method}", [receiver]) : null;
    }

    private static bool IsFile(JavaSyntaxTree tree, JavaNode receiver)
    {
        receiver = JavaSyntaxTree.Unwrap(receiver);
        return receiver.Kind switch
        {
            "object_creation_expression" => tree.IsType(receiver.Field("type"), "java.io.File"),
            "identifier" => tree.IsType(Code.DeclaredType(receiver), "java.io.File"),
            _ => false,
        };
    }

    /// <summary>A containment check in the method: a normalized path tested with <c>startsWith</c>, <c>..</c> rejected, or the name matched.</summary>
    private static bool IsChecked(JavaNode sink)
    {
        if (Code.EnclosingMethod(sink) is not { } method)
        {
            return false;
        }

        var calls = method.Descendants("method_invocation").Select(c => (Name: JavaSyntaxTree.MethodName(c), Call: c)).ToList();
        return calls.Any(c => c.Name == "startsWith") && calls.Any(c => c.Name is not null && Normalizers.Contains(c.Name))
            || calls.Any(c => c.Name == "matches" || c.Name is "contains" or "indexOf" && RejectsParent(c.Call));
    }

    private static bool RejectsParent(JavaNode call) =>
        JavaSyntaxTree.Arguments(call).Any(a => JavaSyntaxTree.StringValue(a) is { } text && text.Contains("..", StringComparison.Ordinal));
}
