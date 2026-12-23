using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>import</c> and <c>require</c> of a path that starts with <c>/</c>.
/// </summary>
[LydiusRule(
    "typescript/absolute-import",
    FindingKind.Sast,
    "Import by absolute path",
    Severity.Low,
    "import and require of a path that starts with /.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6859",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class AbsoluteImportRule() : TypeScriptNodeRule("import_statement", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Source(node) is { } source && TsSyntaxTree.StringValue(source) is ['/', not '/', ..])
        {
            return At(source, "This only works on one machine. Use a relative path, or an alias.");
        }

        return null;
    }

    private static TsNode? Source(TsNode node)
    {
        if (node.Kind == "import_statement")
        {
            return node.Field("source");
        }

        return Ts.Callee(node) == "require" ? Ts.Args(node).FirstOrDefault() : null;
    }
}
