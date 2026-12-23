using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Methods, constructors and local functions with more lines than the project's maximum (80 unless the project sets
/// another).
/// </summary>
[LydiusRule(
    "csharp/method-too-long",
    FindingKind.Sast,
    "Too many lines in a method",
    Severity.Low,
    "Methods, constructors and local functions with more lines than the project's maximum (80 unless the project sets another).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-138",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "Methods with more lines than this are reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 10000)]
public sealed class MethodTooLongRule(RuleParameters? parameters = null) : CSharpNodeRule<BaseMethodDeclarationSyntax>
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 80;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override RuleMatch? Check(BaseMethodDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        var span = node.GetLocation().GetLineSpan();
        var lines = span.EndLinePosition.Line - span.StartLinePosition.Line + 1;
        return node.Body is not null && lines > maximum
            ? At(node, node.ParameterList.OpenParenToken.GetPreviousToken(), $"This method has {lines} lines, more than the {maximum} allowed. Move its steps to methods of their own.")
            : null;
    }
}
