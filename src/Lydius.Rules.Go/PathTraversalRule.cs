using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Files opened, listed, written or removed at a path that holds text from the request.
/// </summary>
[LydiusRule(
    "go/path-traversal",
    FindingKind.Sast,
    "Path from the request",
    Severity.High,
    "Files opened, listed, written or removed at a path that holds text from the request.",
    HelpUri = "https://cwe.mitre.org/data/definitions/22.html",
    Group = "Injection")]
public sealed class PathTraversalRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (G.Called(node) is not { } called || !Functions.TryGetValue(called, out var position))
        {
            return null;
        }

        if (G.Arg(node, position) is not { } path || !RequestData.IsIn(path) || IsCleaned(path) || RequestData.IsChecked(node, path))
        {
            return null;
        }

        return Probes.Contains(called)
            ? new GoRuleMatch(node, "The request can ask whether any file exists (CWE-22). Open files through os.OpenRoot, or check the name with filepath.IsLocal.", Severity.Medium)
            : At(node, "The request can name any file, with ../ (CWE-22). Open files through os.OpenRoot, or check the name with filepath.IsLocal.");
    }

    /// <summary>Functions that take a path, and which argument it is.</summary>
    private static readonly Dictionary<string, int> Functions = new(StringComparer.Ordinal)
    {
        ["os.Open"] = 0,
        ["os.OpenFile"] = 0,
        ["os.Create"] = 0,
        ["os.ReadFile"] = 0,
        ["os.WriteFile"] = 0,
        ["os.Remove"] = 0,
        ["os.RemoveAll"] = 0,
        ["os.Mkdir"] = 0,
        ["os.MkdirAll"] = 0,
        ["os.Rename"] = 1,
        ["os.ReadDir"] = 0,
        ["os.DirFS"] = 0,
        ["os.Stat"] = 0,
        ["os.Lstat"] = 0,
        ["io/ioutil.ReadFile"] = 0,
        ["io/ioutil.WriteFile"] = 0,
        ["io/ioutil.ReadDir"] = 0,
        ["net/http.ServeFile"] = 2,
    };

    private static readonly HashSet<string> Probes = new(StringComparer.Ordinal) { "os.Stat", "os.Lstat" };

    /// <summary><c>filepath.Base(name)</c> leaves no folders, and <c>path.Clean("/" + name)</c> cannot leave the root.</summary>
    private static bool IsCleaned(GoNode path) => path.Descendants("call_expression").Append(path).Any(c => G.Calls(c, "path/filepath.Base", "path.Base", "path/filepath.Localize")
        || G.Calls(c, "path.Clean", "path/filepath.Clean") && G.Arg(c, 0) is { Kind: "binary_expression" } joined && G.Text(joined.Field("left")) == "/")
        || G.Unwrap(path) is { Kind: "identifier" } name && G.Values(name).Any(v => !v.Descendants("identifier").Any(i => i.Text == name.Text) && v.Kind == "call_expression" && IsCleaned(v));
}
