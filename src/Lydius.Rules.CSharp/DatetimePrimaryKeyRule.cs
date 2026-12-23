using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>[Key]</c> properties of type <c>DateTime</c> or <c>DateTimeOffset</c>: databases round them differently, so
/// rows are not found again, and two rows may share one.
/// </summary>
[LydiusRule(
    "csharp/datetime-primary-key",
    FindingKind.Sast,
    "Date used as a primary key",
    Severity.Low,
    "[Key] properties of type DateTime or DateTimeOffset: databases round them differently, so rows are not found again, and two rows may share one.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3363",
    Group = "Reliability")]
public sealed class DatetimePrimaryKeyRule : CSharpNodeRule<PropertyDeclarationSyntax>
{
    protected override RuleMatch? Check(PropertyDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.HasAttribute(node.AttributeLists, "Key") && node.Type.ToString() is "DateTime" or "DateTimeOffset" or "System.DateTime" or "System.DateTimeOffset"
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} is a date used as a primary key. Dates lose precision in databases and may repeat; use a number or a GUID.")
            : null;
}
