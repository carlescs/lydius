using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// SQL built with concatenation or fmt.Sprintf from values that are not constants, given to database/sql, sqlx, pgx or
/// gorm.
/// </summary>
[LydiusRule(
    "go/sql-injection",
    FindingKind.Sast,
    "SQL injection",
    Severity.High,
    "SQL built with concatenation or fmt.Sprintf from values that are not constants, given to database/sql, sqlx, pgx or gorm.",
    HelpUri = "https://cwe.mitre.org/data/definitions/89.html",
    Group = "Injection")]
public sealed partial class SqlInjectionRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (G.Receiver(node) is null || !Methods.Contains(G.Name(node)) || G.Called(node) is not null)
        {
            return null;
        }

        // The context, or sqlx's destination, comes before the SQL.
        foreach (var argument in G.Args(node).Take(3))
        {
            if (Strings.HowBuilt(argument) is { } how && Sql().IsMatch(Strings.Fragments(argument)))
            {
                return At(node, $"SQL is built with {how} (CWE-89). Write a placeholder (? or $1) and pass the value as an argument; take names of tables and columns from a fixed list.");
            }
        }

        return null;
    }

    private static readonly HashSet<string> Methods = new(StringComparer.Ordinal)
    {
        "Query", "QueryContext", "QueryRow", "QueryRowContext", "Exec", "ExecContext", "Prepare", "PrepareContext",
        "Queryx", "QueryxContext", "QueryRowx", "QueryRowxContext", "MustExec", "MustExecContext", "NamedExec", "NamedQuery", "Get", "GetContext", "Select", "SelectContext", "Preparex", "PreparexContext",
        "Raw", "Where", "Order", "Having",
    };

    [GeneratedRegex(@"(?is)^\s*(?:\(\s*)?(?:select\b.+\bfrom\b|select\s|insert\s+into\b|update\s.+\bset\b|delete\s+from\b|replace\s+into\b|merge\s+into\b|with\s.+\bas\b|(?:create|drop|alter|truncate)\s+(?:table|index|view|database|schema|user|role)\b|(?:grant|call|exec)\s)|^\s*(?:where\s+)?\w+(?:\.\w+)?\s*(?:=|<>|like|in|>|<)\s*[('%]", RegexOptions.CultureInvariant)]
    private static partial Regex Sql();
}
