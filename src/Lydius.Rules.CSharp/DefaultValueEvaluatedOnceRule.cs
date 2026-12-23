using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// EF Core's <c>HasDefaultValue</c> given the current time or a new GUID: it is computed once, when the model is
/// built, so every row gets the same value.
/// </summary>
[LydiusRule(
    "csharp/default-value-evaluated-once",
    FindingKind.Sast,
    "Database default evaluated once",
    Severity.Medium,
    "EF Core's HasDefaultValue given the current time or a new GUID: it is computed once, when the model is built, so every row gets the same value.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-8718",
    Group = "Reliability")]
public sealed class DefaultValueEvaluatedOnceRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) == "HasDefaultValue" && node.ArgumentList.Arguments.FirstOrDefault()?.Expression is { } value
            && value.ToString().Split('(')[0].Split('.') is [.., var type, var member] && (type, member) is ("DateTime" or "DateTimeOffset", "Now" or "UtcNow" or "Today") or ("Guid", "NewGuid" or "CreateVersion7")
            ? At(value, "This is computed once, when the model is built, so every row gets the same value. Use HasDefaultValueSql with a database function.")
            : null;
}
