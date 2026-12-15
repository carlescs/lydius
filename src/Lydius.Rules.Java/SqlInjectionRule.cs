using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// SQL built from runtime values (see <see cref="Strings"/>) and run by JDBC (<c>executeQuery</c>, <c>execute</c>,
/// <c>executeUpdate</c>, <c>addBatch</c>, <c>prepareStatement</c>, <c>prepareCall</c>), JPA and Hibernate
/// (<c>createQuery</c>, <c>createNativeQuery</c>, <c>createSQLQuery</c>) or Spring's <c>JdbcTemplate</c>
/// (<c>query</c>, <c>queryForObject</c>, <c>update</c>…). Without types, the string must also read as SQL or JPQL
/// (<c>SELECT … FROM</c>, <c>WHERE x =</c>, …), so other <c>execute</c> and <c>update</c> methods are not reported.
/// A <c>prepareStatement</c> with placeholders and constant SQL is the fix, and is not reported.
/// </summary>
[LydiusRule(
    "java/sql-injection",
    FindingKind.Sast,
    "SQL injection",
    Severity.High,
    "SQL built from runtime values (+, String.format, StringBuilder) and run by JDBC, JPA, Hibernate or JdbcTemplate.",
    HelpUri = "https://cwe.mitre.org/data/definitions/89.html",
    Group = "Injection")]
public sealed partial class SqlInjectionRule : IJavaRule
{
    private static readonly HashSet<string> QueryMethods = new(StringComparer.Ordinal)
    {
        // JDBC Statement and Connection
        "executeQuery", "executeUpdate", "executeLargeUpdate", "execute", "addBatch", "prepareStatement", "prepareCall", "nativeSQL",

        // JPA, Hibernate
        "createQuery", "createNativeQuery", "createSQLQuery", "createNativeMutationQuery", "createMutationQuery",

        // Spring JdbcTemplate
        "query", "queryForObject", "queryForList", "queryForMap", "queryForRowSet", "queryForStream", "update", "batchUpdate",
    };

    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("method_invocation"))
        {
            ct.ThrowIfCancellationRequested();
            if (JavaSyntaxTree.Receiver(call) is null || JavaSyntaxTree.MethodName(call) is not { } method || !QueryMethods.Contains(method)
                || JavaSyntaxTree.Arguments(call) is not [var sql, ..]
                || Strings.HowBuilt(sql) is not { } how
                || !SqlShape().IsMatch(string.Join(' ', Strings.Fragments(sql))))
            {
                continue;
            }

            yield return new JavaRuleMatch(
                call,
                $"The SQL run by {method} is built with {how} (CWE-89): quotes in the value change the query. Use a PreparedStatement with ? placeholders, or named parameters, and pass the values separately.");
        }
    }

    [GeneratedRegex(@"\b(select\s[\s\S]*\bfrom\b|insert\s+into\b|update\s+\S+\s+set\b|delete\s+from\b|where\s+[\w.""`\[\]]+\s*(=|<|>|!=|<>|like\b|in\b)|order\s+by\b|(create|drop|alter|truncate)\s+table\b|^\s*from\s+\w+)", RegexOptions.IgnoreCase)]
    private static partial Regex SqlShape();
}
