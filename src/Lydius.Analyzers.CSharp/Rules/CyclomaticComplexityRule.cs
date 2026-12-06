using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Analyzers.CSharp.Rules;

/// <summary>
/// Methods, constructors, destructors and operators whose <see cref="CyclomaticComplexity"/> is above the maximum:
/// they have too many paths to test and read. Each project sets its maximum (<see cref="ComplexityLimits.Default"/>
/// until it does). The match sits on the parameter list, so editing the body does not change the finding's identity.
/// </summary>
/// <param name="maximum">The highest complexity that is not reported.</param>
public sealed class CyclomaticComplexityRule(int maximum = ComplexityLimits.Default) : ICSharpRule
{
    public string Id => "csharp/cyclomatic-complexity";

    public Severity Severity => Severity.Low;

    public Uri HelpUri { get; } = new("https://en.wikipedia.org/wiki/Cyclomatic_complexity");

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
