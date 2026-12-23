using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Files with more lines than the project's maximum (1000 unless the project sets another).
/// </summary>
[LydiusRule(
    "csharp/file-too-long",
    FindingKind.Sast,
    "Too many lines in a file",
    Severity.Low,
    "Files with more lines than the project's maximum (1000 unless the project sets another).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-104",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "Files with more lines than this are reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 100000)]
public sealed class FileTooLongRule(RuleParameters? parameters = null) : CSharpNodeRule<CompilationUnitSyntax>
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 1000;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override RuleMatch? Check(CompilationUnitSyntax node, SemanticModel model, CancellationToken ct) =>
        node.SyntaxTree.GetText(ct).Lines.Count is var lines && lines > maximum && node.Members.FirstOrDefault() is { } first
            ? At(first, first.GetFirstToken(), $"This file has {lines} lines, more than the {maximum} allowed. Split it by responsibility.")
            : null;
}
