using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// os.Stat to see that a file is missing and then creating it: another process can create it in between.
/// </summary>
[LydiusRule(
    "go/check-then-create-file",
    FindingKind.Sast,
    "File created after asking whether it exists",
    Severity.Low,
    "os.Stat to see that a file is missing and then creating it: another process can create it in between.",
    HelpUri = "https://cwe.mitre.org/data/definitions/367.html",
    Group = "Security configuration")]
public sealed class CheckThenCreateFileRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (G.Called(node) is not ("os.Create" or "os.WriteFile" or "os.OpenFile" or "os.Mkdir" or "io/ioutil.WriteFile") || G.Arg(node, 0) is not { } path || IsExclusive(node))
        {
            return null;
        }

        return node.Ancestors().TakeWhile(a => !G.IsFunction(a)).Any(a => a.Kind == "if_statement" && a.Field("consequence") is { } then && then.StartIndex <= node.StartIndex && then.EndIndex >= node.EndIndex && AsksForMissing(a, path))
            ? At(node, "Another process can create the file, or a link, after the check (CWE-367). Open it with os.O_CREATE|os.O_EXCL and look at the error.") : null;
    }

    private static bool IsExclusive(GoNode call) => G.Arg(call, 1)?.Descendants("field_identifier").Any(f => f.Text == "O_EXCL") == true;

    /// <summary><c>if _, err := os.Stat(path); os.IsNotExist(err)</c>, also with the call on the line before.</summary>
    private static bool AsksForMissing(GoNode statement, GoNode path)
    {
        var condition = statement.Field("condition")!;
        var test = condition.Descendants("call_expression").Append(condition).FirstOrDefault(c => G.Calls(c, "os.IsNotExist") || G.Calls(c, "errors.Is") && c.Tree.Resolve(G.Arg(c, 1)) is "os.ErrNotExist" or "io/fs.ErrNotExist");
        if (test is null || test.Parent is { Kind: "unary_expression" })
        {
            return false;
        }

        return G.Arg(test, 0) is { } error && G.VariablesOf(error).Exists(v => v.Name.StartIndex < test.StartIndex && G.Calls(v.Value, "os.Stat", "os.Lstat") && G.Same(G.Arg(v.Value, 0), path));
    }
}
