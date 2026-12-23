using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>throw new Exception(…)</c>, <c>SystemException</c>, <c>ApplicationException</c> or an exception the runtime
/// reserves (<c>NullReferenceException</c>, <c>IndexOutOfRangeException</c>…): callers cannot catch it on its own.
/// </summary>
[LydiusRule(
    "csharp/general-exception-thrown",
    FindingKind.Sast,
    "General exception thrown",
    Severity.Low,
    "throw new Exception(…), SystemException, ApplicationException or an exception the runtime reserves (NullReferenceException, IndexOutOfRangeException…): callers cannot catch it on its own.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-112",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class GeneralExceptionThrownRule : CSharpNodeRule<BaseObjectCreationExpressionSyntax>
{
    protected override RuleMatch? Check(BaseObjectCreationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is ThrowStatementSyntax or ThrowExpressionSyntax && model.GetTypeInfo(node, ct).Type is { ContainingNamespace.Name: "System" } type
            && type.Name is "Exception" or "SystemException" or "ApplicationException" or "NullReferenceException" or "IndexOutOfRangeException" or "AccessViolationException" or "OutOfMemoryException" or "StackOverflowException"
            ? At(node, $"Callers cannot tell {type.Name} from other failures. Throw a specific exception, or define one.")
            : null;
}
