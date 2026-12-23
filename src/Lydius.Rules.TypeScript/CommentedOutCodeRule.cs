using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Line comments that hold a statement.
/// </summary>
[LydiusRule(
    "typescript/commented-out-code",
    FindingKind.Sast,
    "Code in a comment",
    Severity.Low,
    "Line comments that hold a statement.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-125",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class CommentedOutCodeRule() : TypeScriptNodeRule("comment")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Text.StartsWith("//", StringComparison.Ordinal) && node.Text[2..].Trim() is { Length: > 5 } text && !text.StartsWith("eslint", StringComparison.Ordinal) && !text.StartsWith('@') && !text.Contains("e.g.", StringComparison.OrdinalIgnoreCase) && !text.Contains("http", StringComparison.Ordinal) && Pattern.IsMatch(text) && !Prose.IsMatch(text)
            && node.Tree.Nodes("comment").FirstOrDefault(c => c.StartLine == node.StartLine - 1) is null
            ? At(node, "Remove it; version control keeps the old code.")
            : null;

    private static readonly Regex Pattern = new(@"^(?:(?:const|let|var)\s+[\w${},\s[\]]+=.+;?$|(?:import|export)\s.+['"";}]$|(?:if|for|while|switch)\s*\(.+\)\s*\{?.*[;{}]$|return\b.*;$|[\w$.[\]]+\s*(?:=|\+=|-=)\s*.+;$|(?:await\s+)?[\w$]+(?:\.[\w$]+)*\(.*\);$|\}(?:\s*else.*)?[;)]*$)", RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    private static readonly Regex Prose = new(@"\b(?:the|is|are|because|when|so that|like|see|should|will|gives|returns|means)\s|->|=>\s*\w+$|\.\.\.|…", RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromSeconds(1));
}
