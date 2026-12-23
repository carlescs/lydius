using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>catch (NullReferenceException)</c>: it hides a bug instead of checking for null.
/// </summary>
[LydiusRule(
    "csharp/null-reference-caught",
    FindingKind.Sast,
    "NullReferenceException caught",
    Severity.Medium,
    "catch (NullReferenceException): it hides a bug instead of checking for null.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1696",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class NullReferenceCaughtRule : CSharpNodeRule<CatchDeclarationSyntax>
{
    protected override RuleMatch? Check(CatchDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        Expressions.NameOf(node.Type) == "NullReferenceException" ? At(node, "A null reference is a bug in the code above. Check for null instead of catching it.") : null;
}
