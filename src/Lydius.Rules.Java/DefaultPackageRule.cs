using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes in packages cannot import it, and frameworks do not find it.
/// </summary>
[LydiusRule(
    "java/default-package",
    FindingKind.Sast,
    "Class without a package",
    Severity.Low,
    "Classes in packages cannot import it, and frameworks do not find it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1220",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DefaultPackageRule() : JavaNodeRule("program")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        !node.Tree.Nodes("package_declaration", "module_declaration", "import_declaration", "method_invocation").Any(c => c.Kind is "package_declaration" or "module_declaration") && node.NamedChildren.FirstOrDefault(c => c.Kind is "class_declaration" or "interface_declaration" or "enum_declaration" or "record_declaration") is { } type && J.Has(type, "public") && !node.Tree.Text.Contains("static void main", StringComparison.Ordinal) ? At(type.Field("name")!, "Classes in packages cannot import it. Put it in a package.") : null;
}
