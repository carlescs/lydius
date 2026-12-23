using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// String literals of 5 characters or more written more often than the project's maximum in one file (3 unless the
/// project sets another), attributes left out.
/// </summary>
[LydiusRule(
    "csharp/duplicate-string-literal",
    FindingKind.Sast,
    "String repeated in a file",
    Severity.Low,
    "String literals of 5 characters or more written more often than the project's maximum in one file (3 unless the project sets another), attributes left out.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1192",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum repetitions", "Strings written more often than this in a file are reported once.", Default = DefaultMaximum, Minimum = 1, Maximum = 100)]
public sealed class DuplicateStringLiteralRule(RuleParameters? parameters = null) : ICSharpRule
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct) =>
        SyntaxNodes.Of<LiteralExpressionSyntax>(root)
            .Where(l => l.IsKind(SyntaxKind.StringLiteralExpression) && l.Token.ValueText.Length >= 5 && !l.Ancestors().Any(a => a is AttributeSyntax))
            .GroupBy(l => l.Token.ValueText, StringComparer.Ordinal)
            .Where(g => g.Count() > maximum && !g.Any(l => l.Ancestors().OfType<FieldDeclarationSyntax>().Any(f => f.Modifiers.Any(SyntaxKind.ConstKeyword))))
            .Select(g => new RuleMatch(g.First(), $"This string is written {g.Count()} times in this file. Give it a name in a constant."));
}
