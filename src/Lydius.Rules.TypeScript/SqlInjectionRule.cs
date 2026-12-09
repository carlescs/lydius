using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// SQL built from runtime values (see <see cref="StringFlow"/>) and run by a query method: <c>query</c>,
/// <c>execute</c>, <c>exec</c>, <c>raw</c>, <c>prepare</c>, <c>run</c>, <c>all</c> (pg, mysql, sqlite, knex,
/// Sequelize, TypeORM) and Prisma's <c>$queryRawUnsafe</c>/<c>$executeRawUnsafe</c>. Without types, the string must
/// also read as SQL (<c>SELECT … FROM</c>, <c>INSERT INTO</c>, <c>WHERE x =</c>, …), so a regex's or a shell's
/// <c>exec</c> is not reported. Tagged templates (<c>sql`…${x}`</c>, Prisma's <c>$queryRaw`…`</c>) pass values as
/// parameters and are not reported.
/// </summary>
[LydiusRule(
    "typescript/sql-injection",
    FindingKind.Sast,
    "SQL injection",
    Severity.High,
    "SQL built from runtime values (templates, +, concat) and run by query, execute, raw, prepare or $queryRawUnsafe.",
    HelpUri = "https://cwe.mitre.org/data/definitions/89.html",
    Group = "Injection")]
public sealed partial class SqlInjectionRule : ITypeScriptRule
{
    private const int MaxDepth = 4;

    private static readonly HashSet<string> QueryMethods = new(StringComparer.Ordinal)
    {
        "query", "execute", "exec", "raw", "prepare", "run", "all", "unsafe", "$queryRawUnsafe", "$executeRawUnsafe",
    };

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var call in tree.Root.Descendants("call_expression"))
        {
            if (Calls.Receiver(call) is null || Calls.CalleeName(call) is not { } method || !QueryMethods.Contains(method)
                || StringFlow.Arguments(call) is not [var sql, ..]
                || StringFlow.HowBuilt(sql) is not { } how)
            {
                continue;
            }

            var text = new List<string>();
            Fragments(sql, 0, text);
            if (SqlShape().IsMatch(string.Join(' ', text)))
            {
                yield return new TsRuleMatch(
                    call,
                    $"The SQL run by {method} is built with {how} (CWE-89): quotes in the value change the query. Pass values as parameters (placeholders with a values array, or a tagged sql template).");
            }
        }
    }

    /// <summary>The constant parts of a string expression, through local variables.</summary>
    private static void Fragments(TsNode expression, int depth, List<string> text)
    {
        expression = TsSyntaxTree.Unwrap(expression);
        if (depth > MaxDepth)
        {
            return;
        }

        switch (expression.Kind)
        {
            case "string":
                text.Add(TsSyntaxTree.StringValue(expression) ?? string.Empty);
                break;
            case "template_string":
                text.Add(Substitution().Replace(expression.Text, " "));
                break;
            case "identifier":
                foreach (var value in StringFlow.Values(expression))
                {
                    Fragments(value, depth + 1, text);
                }

                break;
            case "augmented_assignment_expression" when expression.Field("right") is { } right:
                Fragments(right, depth + 1, text);
                break;
            case "binary_expression" or "ternary_expression" or "call_expression" or "member_expression" or "arguments" or "array":
                foreach (var child in expression.NamedChildren)
                {
                    Fragments(child, depth + 1, text);
                }

                break;
        }
    }

    [GeneratedRegex(@"\$\{[^}]*\}")]
    private static partial Regex Substitution();

    [GeneratedRegex(@"\b(select\s[\s\S]*\bfrom\b|insert\s+into\b|update\s+\S+\s+set\b|delete\s+from\b|where\s+[\w.""`\[\]]+\s*(=|<|>|!=|<>|like\b|in\b)|order\s+by\b|(create|drop|alter|truncate)\s+table\b)", RegexOptions.IgnoreCase)]
    private static partial Regex SqlShape();
}
