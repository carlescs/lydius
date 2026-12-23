using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Environment.Exit</c> and <c>Application.Exit</c> outside the entry point: <c>finally</c> blocks and other
/// requests are cut off, and tests end with it.
/// </summary>
[LydiusRule(
    "csharp/exit-call",
    FindingKind.Sast,
    "Process ended from library code",
    Severity.Low,
    "Environment.Exit and Application.Exit outside the entry point: finally blocks and other requests are cut off, and tests end with it.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1147",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ExitCallRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        CallTarget.Of(node, model, ct) is { Name: "Exit" } call && (call.ContainingType?.Is("System.Environment") == true || call.ContainingType?.Is("System.Windows.Forms.Application") == true)
            && node.FirstAncestorOrSelf<TypeDeclarationSyntax>() is { Identifier.ValueText: not "Program" } type && !type.Members.OfType<MethodDeclarationSyntax>().Any(m => m.Identifier.ValueText == "Main")
            ? At(node, "This ends the whole process, running code included. Throw, or return a result the entry point turns into an exit code.")
            : null;
}
