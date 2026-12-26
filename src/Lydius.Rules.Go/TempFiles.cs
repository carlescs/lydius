using Lydius.Analyzers.Go.Syntax;

namespace Lydius.Rules.Go;

/// <summary>Files in the temporary folder that all users of a machine share.</summary>
internal static class TempFiles
{
    public static bool IsCreation(string function) => function is "os.Create" or "os.OpenFile" or "os.WriteFile" or "io/ioutil.WriteFile";

    /// <summary>Whether a path is a fixed name in <c>/tmp</c> or <c>os.TempDir()</c>.</summary>
    public static bool IsShared(GoNode path)
    {
        path = G.Unwrap(path);
        if (path.Kind == "identifier")
        {
            return G.Constant(path) is { } value && value.Kind != "identifier" && IsShared(value);
        }

        if (G.Text(path) is { } text)
        {
            return IsSharedFolder(text);
        }

        List<GoNode> parts = path.Kind switch
        {
            "binary_expression" => [path.Field("left")!, path.Field("right")!],
            "call_expression" when G.Calls(path, "path/filepath.Join", "path.Join") => [.. G.Args(path)],
            _ => [],
        };
        return parts.Count > 1 && parts.Skip(1).All(Strings.IsConstant) && (G.Calls(parts[0], "os.TempDir") || G.Text(parts[0]) is { } folder && IsSharedFolder(folder + "/"));
    }

    // lydius:allow csharp/public-writable-directory: the folders these rules look for; nothing is written there.
    private static bool IsSharedFolder(string path) => path.StartsWith("/tmp/", StringComparison.Ordinal) || path.StartsWith("/var/tmp/", StringComparison.Ordinal);
}
