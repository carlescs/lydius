using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// File paths built from request data (see <see cref="RequestData"/>): the functions of <c>fs</c>,
/// <c>fs/promises</c>, <c>fs-extra</c> and <c>graceful-fs</c>, and Express's <c>res.sendFile</c> and
/// <c>res.download</c>. Not reported: <c>sendFile</c> with a <c>root</c> option (Express keeps the path inside it),
/// a value passed through another function such as <c>path.basename</c>, and a path whose function checks it with
/// <c>startsWith</c>.
/// </summary>
[LydiusRule(
    "typescript/path-traversal",
    FindingKind.Sast,
    "Path traversal",
    Severity.High,
    "File paths built from request data (params, query, body) and passed to fs, res.sendFile or res.download.",
    HelpUri = "https://cwe.mitre.org/data/definitions/22.html",
    Group = "Injection")]
public sealed class PathTraversalRule : ITypeScriptRule
{
    private static readonly HashSet<string> FileModules = new(StringComparer.Ordinal) { "fs", "fs/promises", "fs-extra", "graceful-fs" };

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("call_expression"))
        {
            if (Sink(tree, call) is not { } sink)
            {
                continue;
            }

            var arguments = StringFlow.Arguments(call);
            var path = arguments.Take(sink.Paths).FirstOrDefault(a => RequestData.Contains(a) && !IsChecked(a));
            if (path is not null)
            {
                yield return new TsRuleMatch(
                    call,
                    $"The path passed to {sink.Name} comes from the request (CWE-22): '../' in the value reaches files outside the intended folder. Resolve the path and check that it stays under the base folder, or keep only its file name (path.basename).");
            }
        }
    }

    private sealed record FileSink(string Name, int Paths);

    private static FileSink? Sink(TsSyntaxTree tree, TsNode call)
    {
        if (call.Field("function") is not { } callee)
        {
            return null;
        }

        if (tree.Resolve(callee) is { } target && FileModules.Contains(target.Module) && target.Name is not (ImportedName.Namespace or ImportedName.Default))
        {
            return new FileSink($"{target.Module}.{target.Name}", 2);
        }

        // fs.promises.readFile(…)
        if (TsSyntaxTree.Unwrap(callee) is { Kind: "member_expression" } member && member.Field("object") is { } owner
            && tree.Resolve(owner) is { Module: "fs", Name: "promises" })
        {
            return new FileSink($"fs.promises.{member.Field("property")?.Text}", 2);
        }

        return Calls.CalleeName(call) is "sendFile" or "download" && Calls.Receiver(call) is not null && !HasRootOption(call)
            ? new FileSink($"res.{Calls.CalleeName(call)}", 1)
            : null;
    }

    private static bool HasRootOption(TsNode call) => StringFlow.Arguments(call).Any(a => a.Kind == "object"
        && a.NamedChildren.Any(p => p.Kind is "pair" && p.Field("key")?.Text == "root" || p.Kind == "shorthand_property_identifier" && p.Text == "root"));

    /// <summary>A variable whose function calls <c>startsWith</c> on it, as a containment check does.</summary>
    private static bool IsChecked(TsNode argument)
    {
        argument = TsSyntaxTree.Unwrap(argument);
        return argument.Kind == "identifier" && Calls.EnclosingFunction(argument) is { } function
            && function.Descendants("call_expression").Any(c => Calls.CalleeName(c) == "startsWith" && Calls.Receiver(c)?.Text == argument.Text);
    }
}
