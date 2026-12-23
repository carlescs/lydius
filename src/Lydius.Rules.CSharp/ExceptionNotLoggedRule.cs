using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Error and warning logs in a <c>catch</c> that do not pass the exception to the logger, so its type and stack trace
/// are lost.
/// </summary>
[LydiusRule(
    "csharp/exception-not-logged",
    FindingKind.Sast,
    "Caught exception left out of the log",
    Severity.Low,
    "Error and warning logs in a catch that do not pass the exception to the logger, so its type and stack trace are lost.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6667",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ExceptionNotLoggedRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (Facts.CalledName(node) is not ("LogError" or "LogCritical") || !LogTemplates.IsLogger(node, model, ct)
            || node.Ancestors().TakeWhile(a => a is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).OfType<CatchClauseSyntax>().FirstOrDefault() is not { } clause)
        {
            return null;
        }

        var name = clause.Declaration?.Identifier.ValueText;
        var rethrown = clause.Block.DescendantNodes().Any(n => n is ThrowStatementSyntax or ThrowExpressionSyntax);
        return !rethrown && (string.IsNullOrEmpty(name) || !node.ArgumentList.Arguments.Any(a => a.Expression is IdentifierNameSyntax id && id.Identifier.ValueText == name))
            && !clause.Block.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(i => i != node && i.ArgumentList.Arguments.Any(a => a.Expression is IdentifierNameSyntax id && id.Identifier.ValueText == name))
            ? At(node, "This log leaves out the exception, so its stack trace is lost. Pass it as the first argument.")
            : null;
    }
}
