using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// SQL text built from runtime values (see <see cref="StringFlow"/>) reaching a command: ADO.NET
/// <c>CommandText</c> and command constructors, EF Core's <c>FromSqlRaw/ExecuteSqlRaw/SqlQueryRaw</c>
/// and Dapper's query methods. EF Core's <c>FromSql($"…")</c> and <c>ExecuteSql($"…")</c> turn
/// interpolations into parameters, so they are safe and not reported.
/// </summary>
[LydiusRule(
    "csharp/sql-injection",
    FindingKind.Sast,
    "SQL injection",
    Severity.High,
    "SQL built by concatenation, interpolation, string.Format or StringBuilder and passed to ADO.NET, EF Core raw SQL or Dapper.",
    HelpUri = "https://cwe.mitre.org/data/definitions/89.html",
    Group = "Injection")]
public sealed class SqlInjectionRule : ICSharpRule
{
    private const string DbCommand = "System.Data.IDbCommand";

    /// <summary>Provider command types, for when the provider package is not restored.</summary>
    private static readonly HashSet<string> CommandTypeNames = new(StringComparer.Ordinal)
    {
        "SqlCommand", "NpgsqlCommand", "SqliteCommand", "MySqlCommand", "OracleCommand", "OleDbCommand", "OdbcCommand", "DbCommand",
    };

    private static readonly HashSet<string> EfRawMethods = new(StringComparer.Ordinal)
    {
        "FromSqlRaw", "ExecuteSqlRaw", "ExecuteSqlRawAsync", "SqlQueryRaw",
    };

    private static readonly HashSet<string> DapperMethods = new(StringComparer.Ordinal)
    {
        "Query", "QueryAsync", "QueryFirst", "QueryFirstAsync", "QueryFirstOrDefault", "QueryFirstOrDefaultAsync",
        "QuerySingle", "QuerySingleAsync", "QuerySingleOrDefault", "QuerySingleOrDefaultAsync", "QueryMultiple", "QueryMultipleAsync",
        "Execute", "ExecuteAsync", "ExecuteScalar", "ExecuteScalarAsync", "ExecuteReader", "ExecuteReaderAsync",
    };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            var (sink, sql) = node switch
            {
                AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) => CommandText(assignment, model, ct),
                BaseObjectCreationExpressionSyntax creation => Constructor(creation, model, ct),
                InvocationExpressionSyntax invocation => Query(invocation, model, ct),
                _ => (null, null),
            };

            if (sink is not null && sql is not null && StringFlow.HowBuilt(sql, model, ct) is { } how)
            {
                yield return new RuleMatch(
                    node,
                    $"SQL passed to {sink} is built with {how} (CWE-89). Pass values as parameters (@name) instead of putting them in the SQL text.");
            }
        }
    }

    private static (string?, ExpressionSyntax?) CommandText(AssignmentExpressionSyntax assignment, SemanticModel model, CancellationToken ct)
    {
        var name = assignment.Left switch
        {
            IdentifierNameSyntax id => id.Identifier.ValueText,
            MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText,
            MemberBindingExpressionSyntax b => b.Name.Identifier.ValueText,
            _ => null,
        };
        if (name != "CommandText")
        {
            return (null, null);
        }

        var owner = model.GetSymbolInfo(assignment.Left, ct).Symbol?.ContainingType;
        var isCommand = owner is null
            || owner.TypeKind == TypeKind.Error
            || TypeRef.SelfAndBases(owner).Any(t => t.Is(DbCommand) || CommandTypeNames.Contains(t.Name));
        return isCommand ? ("CommandText", assignment.Right) : (null, null);
    }

    private static (string?, ExpressionSyntax?) Constructor(BaseObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken ct)
    {
        var type = model.GetTypeInfo(creation, ct).Type;
        var isCommand = type is { TypeKind: not TypeKind.Error }
            ? TypeRef.SelfAndBases(type).Any(t => t.Is(DbCommand))
            : type is not null && CommandTypeNames.Contains(type.Name);
        if (!isCommand)
        {
            return (null, null);
        }

        var constructor = model.GetSymbolInfo(creation, ct).Symbol as IMethodSymbol;
        var argument = CallTarget.FindArgument(creation.ArgumentList, constructor, "cmdText", 0)
            ?? CallTarget.FindArgument(creation.ArgumentList, constructor, "commandText", 0);
        return argument is not null && (constructor is null || model.GetTypeInfo(argument.Expression, ct).ConvertedType?.SpecialType == SpecialType.System_String)
            ? ($"new {type!.Name}", argument.Expression)
            : (null, null);
    }

    private static (string?, ExpressionSyntax?) Query(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (CallTarget.Of(invocation, model, ct) is not { } call)
        {
            return (null, null);
        }

        return EfQuery(call, invocation) is { Item2: not null } ef ? ef : DapperQuery(call, invocation);
    }

    /// <summary>Raw SQL passed to EF Core. Resolved: an EF Core relational extension. Unresolved: trust the distinctive name.</summary>
    private static (string?, ExpressionSyntax?) EfQuery(CallTarget call, InvocationExpressionSyntax invocation)
    {
        if (!EfRawMethods.Contains(call.Name)
            || (call.Symbol is not null && call.ContainingType is not { Name: "RelationalQueryableExtensions" or "RelationalDatabaseFacadeExtensions" }))
        {
            return (null, null);
        }

        var sql = call.Argument(invocation.ArgumentList, "sql", 0);
        return sql is null ? (null, null) : (call.Name, sql.Expression);
    }

    /// <summary>
    /// SQL passed to Dapper: extension form conn.Query(sql) or static form SqlMapper.Query(conn, sql); resolved calls go
    /// by parameter name.
    /// </summary>
    private static (string?, ExpressionSyntax?) DapperQuery(CallTarget call, InvocationExpressionSyntax invocation)
    {
        if (!DapperMethods.Contains(call.Name)
            || !(call.ContainingType is { Name: "SqlMapper" }
                || (call.Symbol is null && call.ReceiverTypes.Any(t => t.Name.EndsWith("Connection", StringComparison.Ordinal)))))
        {
            return (null, null);
        }

        var isStaticForm = invocation.Expression is MemberAccessExpressionSyntax { Expression: var target }
            && TypeRef.FromSyntax(target) is { Name: "SqlMapper" };
        var sql = call.Argument(invocation.ArgumentList, "sql", isStaticForm ? 1 : 0);
        return sql is null ? (null, null) : ($"Dapper's {call.Name}", sql.Expression);
    }
}
