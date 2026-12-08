using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Methods, constructors, destructors and operators whose <see cref="CyclomaticComplexity"/> is above the maximum:
/// they have too many paths to test and read. Each project sets its maximum on its Rules tab (the <c>max</c> parameter,
/// <see cref="DefaultMaximum"/> until it does). The match sits on the parameter list, so editing the body does not change the finding's identity.
/// </summary>
/// <param name="maximum">The highest complexity that is not reported.</param>
[LydiusRule(
    "csharp/cyclomatic-complexity",
    FindingKind.Sast,
    "Cyclomatic complexity",
    Severity.Low,
    "Methods, constructors and operators whose cyclomatic complexity is above the project's maximum (15 unless the project sets another).",
    HelpUri = "https://en.wikipedia.org/wiki/Cyclomatic_complexity")]
[RuleParameter(
    MaximumParameter,
    RuleParameterType.Integer,
    "Maximum complexity",
    "The highest cyclomatic complexity a method may have without being reported.",
    Default = DefaultMaximum,
    Minimum = 1,
    Maximum = 1000)]
public sealed class CyclomaticComplexityRule(int maximum = CyclomaticComplexityRule.DefaultMaximum) : ICSharpRule
{
    /// <summary>The parameter holding the project's maximum.</summary>
    public const string MaximumParameter = "max";

    /// <summary>The maximum of a project that never set one.</summary>
    public const int DefaultMaximum = 15;

    /// <summary>Takes the maximum from the project's <see cref="MaximumParameter"/>.</summary>
    public CyclomaticComplexityRule(RuleParameters parameters)
        : this((parameters ?? throw new ArgumentNullException(nameof(parameters))).GetInt32(MaximumParameter, DefaultMaximum))
    {
    }

    /// <summary>The highest complexity a member may have without being reported.</summary>
    public int Maximum { get; } = maximum >= 0 ? maximum : throw new ArgumentOutOfRangeException(nameof(maximum));

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var member in root.DescendantNodes().OfType<BaseMethodDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (member.Body is null && member.ExpressionBody is null)
            {
                continue;
            }

            var breakdown = CyclomaticComplexity.Analyze(member, Maximum);
            if (breakdown.Complexity > Maximum)
            {
                yield return new RuleMatch(
                    member.ParameterList,
                    $"'{NameOf(member)}' has a cyclomatic complexity of {breakdown.Complexity}, above the maximum of {Maximum}. Split it into smaller methods.",
                    SnippetNode: member,
                    Complexity: breakdown);
            }
        }
    }

    private static string NameOf(BaseMethodDeclarationSyntax member) => member switch
    {
        MethodDeclarationSyntax m => m.Identifier.ValueText,
        ConstructorDeclarationSyntax c => c.Identifier.ValueText,
        DestructorDeclarationSyntax d => "~" + d.Identifier.ValueText,
        OperatorDeclarationSyntax o => "operator " + o.OperatorToken.ValueText,
        ConversionOperatorDeclarationSyntax c => "operator " + c.Type,
        _ => "member",
    };
}
