using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Names of entries in a zip or tar archive joined to a path without checking that they stay in the folder.
/// </summary>
[LydiusRule(
    "go/zip-slip",
    FindingKind.Sast,
    "Archive entry written outside its folder",
    Severity.High,
    "Names of entries in a zip or tar archive joined to a path without checking that they stay in the folder.",
    HelpUri = "https://cwe.mitre.org/data/definitions/22.html",
    Group = "Injection")]
public sealed partial class ZipSlipRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (!G.Calls(node, "path/filepath.Join", "path.Join") || G.Text(G.Arg(node, 0)) == "/" || !G.Args(node).Skip(1).Any(IsEntryName) || G.Declaration(node) is not { } function)
        {
            return null;
        }

        // A check may come before the path is made or after it.
        var isChecked = function.Descendants("call_expression").Any(c => G.Name(c) is "IsLocal" or "HasPrefix" or "Rel" or "OpenRoot" or "SecureJoin" or "Contains" || Check().IsMatch(G.Name(c)));
        return isChecked ? null : At(node, "An entry called ../../x is written outside the folder (CWE-22). Check the name with filepath.IsLocal first.");
    }

    /// <summary><c>f.Name</c> of an entry of <c>archive/zip</c>, or <c>header.Name</c> of <c>archive/tar</c>.</summary>
    private static bool IsEntryName(GoNode node)
    {
        node = G.Unwrap(node);
        if (node.Kind == "identifier")
        {
            return G.Values(node).Any(v => v.Kind == "selector_expression" && IsEntryName(v));
        }

        if (node is not { Kind: "selector_expression" } || node.Field("field")?.Text != "Name" || node.Field("operand") is not { Kind: "identifier" } entry)
        {
            return false;
        }

        return G.TypeOf(entry) is "archive/zip.File" or "archive/tar.Header"
            || G.VariablesOf(entry).Exists(v => v.Value is { } value && (v.Statement.Kind == "range_clause" && value.Kind == "selector_expression" && value.Field("field")?.Text == "File" && node.Tree.Imports.Values.Contains("archive/zip")
                || G.Name(value) == "Next" && node.Tree.Imports.Values.Contains("archive/tar")));
    }

    [GeneratedRegex("(?i)valid|safe|check|sanit|inside|within", RegexOptions.CultureInvariant)]
    private static partial Regex Check();
}
