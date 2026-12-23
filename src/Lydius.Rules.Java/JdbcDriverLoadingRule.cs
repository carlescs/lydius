using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Class.forName("com.mysql.jdbc.Driver")</c>: drivers register themselves.
/// </summary>
[LydiusRule(
    "java/jdbc-driver-loading",
    FindingKind.Sast,
    "JDBC driver loaded by hand",
    Severity.Info,
    "Class.forName(\"com.mysql.jdbc.Driver\"): drivers register themselves.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4925",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class JdbcDriverLoadingRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "forName" && J.Receiver(node)?.Text == "Class" && J.Text(J.Arg(node, 0)) is { } name && (name.EndsWith("Driver", StringComparison.Ordinal) || name.EndsWith("JDBC", StringComparison.Ordinal)) ? At(node, "Drivers register themselves since JDBC 4. Remove this.") : null;
}
