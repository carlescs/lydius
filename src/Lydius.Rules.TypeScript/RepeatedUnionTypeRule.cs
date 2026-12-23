using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// A union of three or more types that a file writes three times or more.
/// </summary>
[LydiusRule(
    "typescript/repeated-union-type",
    FindingKind.Sast,
    "Same union type written several times",
    Severity.Info,
    "A union of three or more types that a file writes three times or more.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4323",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RepeatedUnionTypeRule : ITypeScriptRule
{
    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return tree.Nodes("union_type")
            .Where(u => u.Parent?.Kind is not ("union_type" or "type_alias_declaration") && u.Text.Count(c => c == '|') >= 2)
            .GroupBy(u => string.Join(' ', u.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)), StringComparer.Ordinal)
            .Where(g => g.Count() > 2)
            .Select(g => new TsRuleMatch(g.First(), $"This union is written {g.Count()} times in this file. Give it a name with type."));
    }
}
