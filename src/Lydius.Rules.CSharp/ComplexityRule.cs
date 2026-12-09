using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Shared logic of the complexity rules: methods, constructors, destructors and operators whose complexity is above
/// the maximum. Each project sets every rule's maximum (<c>max</c>) on its Rules tab. The match sits on the parameter
/// list, so editing the body does not change the finding's identity.
/// </summary>
public abstract class ComplexityRule : ICSharpRule
{
    /// <summary>The parameter holding the project's maximum.</summary>
    public const string MaximumParameter = "max";

    /// <summary>The maximum of a project that never set one.</summary>
    public const int DefaultMaximum = 15;

    /// <param name="maximum">The highest complexity that is not reported.</param>
    protected ComplexityRule(int maximum) =>
        Maximum = maximum >= 0 ? maximum : throw new ArgumentOutOfRangeException(nameof(maximum));

    /// <summary>The highest complexity a member may have without being reported.</summary>
    public int Maximum { get; }

    /// <summary>The metric's name in messages, lower case ("cyclomatic", "cognitive").</summary>
    protected abstract string Label { get; }

    /// <summary>Calculates <paramref name="member"/>'s complexity.</summary>
    protected abstract ComplexityBreakdown Calculate(BaseMethodDeclarationSyntax member, SemanticModel model);

    /// <summary>Reads the maximum from the project's <see cref="RuleParameters"/>.</summary>
    protected static int MaximumOf(Plugins.RuleParameters parameters) =>
        (parameters ?? throw new ArgumentNullException(nameof(parameters))).GetInt32(MaximumParameter, DefaultMaximum);

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var member in root.DescendantNodes().OfType<BaseMethodDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (member.Body is null && member.ExpressionBody is null)
            {
                continue;
            }

            var breakdown = Calculate(member, model);
            if (breakdown.Complexity > Maximum)
            {
                yield return new RuleMatch(
                    member.ParameterList,
                    $"'{NameOf(member)}' has a {Label} complexity of {breakdown.Complexity}, above the maximum of {Maximum}. Split it into smaller methods.",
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
