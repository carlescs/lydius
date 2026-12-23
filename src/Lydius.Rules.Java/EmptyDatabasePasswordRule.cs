using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>DriverManager.getConnection(url, user, "")</c>.
/// </summary>
[LydiusRule(
    "java/empty-database-password",
    FindingKind.Sast,
    "Database without a password",
    Severity.High,
    "DriverManager.getConnection(url, user, \"\").",
    HelpUri = "https://cwe.mitre.org/data/definitions/521.html",
    Group = "Authentication")]
public sealed class EmptyDatabasePasswordRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsStaticCall(node, "java.sql.DriverManager", "getConnection") && J.Args(node) is [_, _, { } password] && J.Text(password)?.Length == 0 ? At(node, "Anyone who reaches the database can sign in (CWE-521). Give the user a password, and read it from configuration.") : null;
}
