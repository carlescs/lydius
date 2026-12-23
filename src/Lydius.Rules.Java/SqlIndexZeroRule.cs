using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>resultSet.getString(0)</c> and <c>statement.setString(0, …)</c>: they count from 1. Also parameters beyond the
/// number of <c>?</c>.
/// </summary>
[LydiusRule(
    "java/sql-index-zero",
    FindingKind.Sast,
    "Column or parameter 0",
    Severity.High,
    "resultSet.getString(0) and statement.setString(0, …): they count from 1. Also parameters beyond the number of ?.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2695",
    Group = "Reliability")]
public sealed class SqlIndexZeroRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        var name = J.Name(node);
        var receiver = J.Receiver(node);
        if (J.Arg(node, 0) is not { } first || J.Integer(first) is not { } index)
        {
            return null;
        }

        if (index == 0 && (name.StartsWith("get", StringComparison.Ordinal) && J.Is(receiver, "java.sql.ResultSet") || name.StartsWith("set", StringComparison.Ordinal) && J.Is(receiver, "java.sql.PreparedStatement") && J.Args(node).Count > 1))
        {
            return At(first, "JDBC counts from 1, so this throws.");
        }

        return name.StartsWith("set", StringComparison.Ordinal) && J.Args(node).Count > 1 && J.Is(receiver, "java.sql.PreparedStatement") && J.VariableOf(receiver) is { Value: { } created } && J.Name(created) == "prepareStatement" && J.Arg(created, 0) is { Kind: "string_literal" } sql && J.Text(sql) is { } text && !text.Contains('\'', StringComparison.Ordinal) && index > text.Count(c => c == '?')
            ? At(first, $"The statement has {text.Count(c => c == '?')} parameters.") : null;
    }
}
