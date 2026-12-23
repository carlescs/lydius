using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>reader.readAsText(blob)</c> and <c>readAsArrayBuffer</c>, where <c>await blob.text()</c> and
/// <c>arrayBuffer()</c> need no events.
/// </summary>
[LydiusRule(
    "typescript/file-reader",
    FindingKind.Sast,
    "FileReader instead of a promise",
    Severity.Info,
    "reader.readAsText(blob) and readAsArrayBuffer, where await blob.text() and arrayBuffer() need no events.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7756",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class FileReaderRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Calls.CalleeName(node) is ("readAsText" or "readAsArrayBuffer") and var name && Ts.Args(node).Count == 1 && node.Tree.Nodes("new_expression").Any(n => Ts.Callee(n) == "FileReader"))
        {
            return At(node, $"Write await {Ts.Args(node)[0].Text}.{(name == "readAsText" ? "text" : "arrayBuffer")}().");
        }

        return null;
    }
}
