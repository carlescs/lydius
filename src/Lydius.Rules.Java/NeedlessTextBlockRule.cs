using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>"""…"""</c> for a single line without quotes in it, and <c>\"</c> or <c>\n</c> in one, which can be written as
/// they are.
/// </summary>
[LydiusRule(
    "java/needless-text-block",
    FindingKind.Sast,
    "Text block for one line, or with needless escapes",
    Severity.Info,
    "\"\"\"…\"\"\" for a single line without quotes in it, and \\\" or \\n in one, which can be written as they are.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5663",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed partial class NeedlessTextBlockRule() : JavaNodeRule("string_literal")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Text.StartsWith("\"\"\"", StringComparison.Ordinal) && node.Text[3..^3] is var text)
        {
            if (text.Trim().Length > 0 && !text.Trim().Contains('\n', StringComparison.Ordinal) && !text.Contains('"', StringComparison.Ordinal) && !text.TrimEnd(' ', '\t').EndsWith('\n'))
            {
                return At(node, "One line needs no text block. Write \"…\".");
            }

            return Escapes().IsMatch(text) ? At(node, "In a text block, write quotes and line breaks as they are.") : null;
        }

        return null;
    }

    [GeneratedRegex(@"(?<!\\)(?:\\\\)*\\(?:n|""(?!""))", RegexOptions.CultureInvariant)]
    private static partial Regex Escapes();
}
