using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Code and expression injection (CWE-94): code or expressions built from runtime values (or passed directly
/// from HTTP request input) to Roslyn scripting (<c>CSharpScript.EvaluateAsync/RunAsync/Create</c>),
/// <c>CodeDomProvider.CompileAssemblyFromSource</c>, <c>DataTable.Compute</c> or
/// <c>DynamicExpressionParser.ParseLambda</c>.
/// </summary>
[LydiusRule(
    "csharp/code-injection",
    FindingKind.Sast,
    "Code injection",
    Severity.High,
    "Dynamic code or filter expressions built from runtime values or request inputs and passed to CSharpScript, CodeDomProvider, DataTable.Compute or DynamicExpressionParser.",
    HelpUri = "https://cwe.mitre.org/data/definitions/94.html")]
public sealed class CodeInjectionRule : ICSharpRule
{
    private const string CSharpScript = "Microsoft.CodeAnalysis.CSharp.Scripting.CSharpScript";
    private const string CodeDomProvider = "System.CodeDom.Compiler.CodeDomProvider";
    private const string DataTable = "System.Data.DataTable";
    private const string DynamicParser = "System.Linq.Dynamic.Core.DynamicExpressionParser";

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();

            if (CallTarget.Of(invocation, model, ct) is not { } call)
            {
                continue;
            }

            foreach (var (sink, expr) in Sinks(call, invocation, model, ct))
            {
                if (StringFlow.HowBuilt(expr, model, ct) is { } how)
                {
                    yield return new RuleMatch(
                        invocation,
                        $"Code or expression passed to {sink} is built with {how}, allowing arbitrary code or expression execution (CWE-94). Use fixed expressions or pass runtime data through parameters/globals.");
                    break;
                }

                if (WebEndpoint.IsHttpHandler(invocation, model, ct) && WebEndpoint.IsUntrustedInput(expr, model, ct))
                {
                    yield return new RuleMatch(
                        invocation,
                        $"Caller-supplied input reaches {sink} directly, allowing arbitrary code or expression execution (CWE-94). Never evaluate code or filter expressions supplied by a request.");
                    break;
                }
            }
        }
    }

    private static IEnumerable<(string Sink, ExpressionSyntax Expression)> Sinks(
        CallTarget call, InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (call.Name is "EvaluateAsync" or "RunAsync" or "Create" && IsCSharpScript(call, invocation)
            && call.Argument(invocation.ArgumentList, "code", 0) is { } code
            && IsStringExpression(code.Expression, model, ct))
        {
            yield return ($"CSharpScript.{call.Name}", code.Expression);
            yield break;
        }

        if (call.Name == "CompileAssemblyFromSource"
            && (call.ContainingType is { IsResolved: true } cdp && cdp.Is(CodeDomProvider)
                || call.ReceiverTypes.Any(t => t.Is(CodeDomProvider))))
        {
            foreach (var arg in invocation.ArgumentList.Arguments.Skip(1))
            {
                yield return ("CodeDomProvider.CompileAssemblyFromSource", arg.Expression);
            }

            yield break;
        }

        if (call.Name == "Compute" && IsDataTable(call)
            && invocation.ArgumentList.Arguments.Count >= 1)
        {
            if (call.Argument(invocation.ArgumentList, "expression", 0) is { } expression)
            {
                yield return ("DataTable.Compute", expression.Expression);
            }

            if (call.Argument(invocation.ArgumentList, "filter", 1) is { } filter)
            {
                yield return ("DataTable.Compute", filter.Expression);
            }

            yield break;
        }

        if (call.Name == "ParseLambda" && IsDynamicParser(call, invocation))
        {
            foreach (var arg in invocation.ArgumentList.Arguments.Where(arg => IsStringExpression(arg.Expression, model, ct)))
            {
                yield return ("DynamicExpressionParser.ParseLambda", arg.Expression);
            }
        }
    }

    private static bool IsCSharpScript(CallTarget call, InvocationExpressionSyntax invocation) =>
        call.ContainingType is { IsResolved: true } resolved
            ? resolved.Is(CSharpScript)
            : invocation.Expression is MemberAccessExpressionSyntax { Expression: var r } && TypeRef.FromSyntax(r) is { Name: "CSharpScript" };

    private static bool IsDataTable(CallTarget call) =>
        call.ContainingType is { IsResolved: true } resolved
            ? resolved.Is(DataTable) || call.ReceiverTypes.Any(r => r.Is(DataTable))
            : call.ReceiverTypes.Any(r => r.Name == "DataTable");

    private static bool IsDynamicParser(CallTarget call, InvocationExpressionSyntax invocation) =>
        call.ContainingType is { IsResolved: true } resolved
            ? resolved.Is(DynamicParser)
            : invocation.Expression is MemberAccessExpressionSyntax { Expression: var r } && TypeRef.FromSyntax(r) is { Name: "DynamicExpressionParser" };

    private static bool IsStringExpression(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetTypeInfo(expression, ct).ConvertedType is not { } type
        || type.SpecialType == SpecialType.System_String
        || type.TypeKind == TypeKind.Error;
}
