using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>import java.util.*;</c>.
/// </summary>
[LydiusRule(
    "java/wildcard-import",
    FindingKind.Sast,
    "Import of a whole package",
    Severity.Info,
    "import java.util.*;.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2208",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class WildcardImportRule() : JavaNodeRule("import_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.Any(c => c.Kind == "asterisk") && !node.Text.StartsWith("import static", StringComparison.Ordinal) ? At(node, "Two packages may have the same name. Import the types you use.") : null;
}
