using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>async void</c> methods, local functions and lambdas/anonymous methods converted to void-returning
/// delegates (such as <c>Action</c> in <c>List&lt;T&gt;.ForEach</c>). Callers cannot await them and any
/// unhandled exception crashes the process.
/// <para>
/// Event handlers are excluded: methods with the standard <c>(object, EventArgs)</c> signature (including
/// subclasses and unresolved <c>*EventArgs</c> types), <c>override</c> methods taking an <c>EventArgs</c>
/// parameter (WinForms/WPF <c>On*</c> overrides), handlers attached to an <c>event</c> with <c>+=</c>/<c>-=</c>,
/// and lambdas converted to <c>*EventHandler</c> delegates.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/async-void",
    FindingKind.Sast,
    "Async void",
    Severity.Medium,
    "Async methods, local functions and lambdas returning void (excluding event handlers), whose unhandled exceptions cannot be caught by callers and crash the process.",
    HelpUri = "https://cwe.mitre.org/data/definitions/248.html",
    Group = "Reliability")]
public sealed class AsyncVoidRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        HashSet<IMethodSymbol>? subscribedMethods = null;

        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();

            switch (node)
            {
                case MethodDeclarationSyntax method
                    when IsAsync(method.Modifiers) && IsVoid(method.ReturnType)
                    && !IsEventHandlerSignature(method.ParameterList, model, ct)
                    && !IsEventOverride(method, model, ct)
                    && !IsSubscribedMethod(method, root, model, ref subscribedMethods, ct):
                    yield return new RuleMatch(
                        method.ReturnType,
                        $"Async method '{method.Identifier.ValueText}' returns void: callers cannot await it and unhandled exceptions crash the process (CWE-248). Return Task instead, unless this is an event handler.");
                    break;

                case LocalFunctionStatementSyntax local
                    when IsAsync(local.Modifiers) && IsVoid(local.ReturnType)
                    && !IsEventHandlerSignature(local.ParameterList, model, ct)
                    && !IsSubscribedMethod(local, root, model, ref subscribedMethods, ct):
                    yield return new RuleMatch(
                        local.ReturnType,
                        $"Async local function '{local.Identifier.ValueText}' returns void: callers cannot await it and unhandled exceptions crash the process (CWE-248). Return Task instead.");
                    break;

                case AnonymousFunctionExpressionSyntax anonymous
                    when anonymous.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword):
                    if (CheckAnonymousFunction(anonymous, model, ct) is { } match)
                    {
                        yield return match;
                    }

                    break;
            }
        }
    }

    private static RuleMatch? CheckAnonymousFunction(AnonymousFunctionExpressionSyntax anonymous, SemanticModel model, CancellationToken ct)
    {
        var explicitVoid = anonymous is ParenthesizedLambdaExpressionSyntax { ReturnType: { } returnType } && IsVoid(returnType);
        var converted = model.GetTypeInfo(anonymous, ct).ConvertedType as INamedTypeSymbol;
        var delegateReturnsVoid = converted is { TypeKind: TypeKind.Delegate, DelegateInvokeMethod.ReturnsVoid: true };

        if (!explicitVoid && !delegateReturnsVoid)
        {
            return null;
        }

        if (IsSubscribedToEvent(anonymous, model, ct))
        {
            return null;
        }

        if (converted is { TypeKind: TypeKind.Delegate } && IsEventHandlerDelegate(converted))
        {
            return null;
        }

        if (explicitVoid && converted is null or { TypeKind: TypeKind.Error }
            && anonymous is ParenthesizedLambdaExpressionSyntax parenthesized
            && IsEventHandlerSignature(parenthesized.ParameterList, model, ct))
        {
            return null;
        }

        var kind = anonymous is AnonymousMethodExpressionSyntax ? "Async anonymous method" : "Async lambda";
        var message = converted is { TypeKind: TypeKind.Delegate }
            ? $"{kind} is converted to void-returning delegate '{converted.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}': callers cannot await it and unhandled exceptions crash the process (CWE-248). Use a Task-returning delegate such as Func<Task> instead."
            : $"{kind} returns void: callers cannot await it and unhandled exceptions crash the process (CWE-248). Return Task instead.";

        return new RuleMatch(anonymous, message);
    }

    private static bool IsAsync(SyntaxTokenList modifiers) => modifiers.Any(SyntaxKind.AsyncKeyword);

    private static bool IsVoid(TypeSyntax? type) =>
        type is PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.VoidKeyword };

    /// <summary>Standard .NET event handler: <c>(object? sender, EventArgs e)</c> or any <c>*EventArgs</c> second parameter.</summary>
    private static bool IsEventHandlerSignature(ParameterListSyntax? parameters, SemanticModel model, CancellationToken ct) =>
        parameters is { Parameters.Count: 2 }
        && IsObjectType(parameters.Parameters[0], model, ct)
        && IsEventArgsType(parameters.Parameters[1], model, ct);

    /// <summary>WinForms/WPF protected event-raising overrides such as <c>protected override async void OnStartup(StartupEventArgs e)</c>.</summary>
    private static bool IsEventOverride(MethodDeclarationSyntax method, SemanticModel model, CancellationToken ct) =>
        method.Modifiers.Any(SyntaxKind.OverrideKeyword)
        && method.ParameterList.Parameters.Count == 1
        && IsEventArgsType(method.ParameterList.Parameters[0], model, ct);

    private static bool IsObjectType(ParameterSyntax parameter, SemanticModel model, CancellationToken ct)
    {
        if (parameter.Type is null)
        {
            return false;
        }

        var syntax = parameter.Type is NullableTypeSyntax nullable ? nullable.ElementType : parameter.Type;
        if (syntax is PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.ObjectKeyword })
        {
            return true;
        }

        return model.GetTypeInfo(parameter.Type, ct).Type?.SpecialType == SpecialType.System_Object;
    }

    private static bool IsEventArgsType(ParameterSyntax parameter, SemanticModel model, CancellationToken ct)
    {
        if (parameter.Type is null)
        {
            return false;
        }

        var type = model.GetTypeInfo(parameter.Type, ct).Type;
        if (type is { TypeKind: not TypeKind.Error })
        {
            return IsEventArgsSymbol(type);
        }

        return WrittenTypeName(parameter.Type)?.EndsWith("EventArgs", StringComparison.Ordinal) == true;
    }

    private static bool IsEventArgsSymbol(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments.Length: 1 } nullable)
        {
            type = nullable.TypeArguments[0];
        }

        return TypeRef.SelfAndBases(type).Any(t => t.Is("System.EventArgs"))
            || type.Name.EndsWith("EventArgs", StringComparison.Ordinal);
    }

    private static bool IsEventHandlerDelegate(INamedTypeSymbol delegateType) =>
        delegateType.Name.EndsWith("EventHandler", StringComparison.Ordinal)
        || (delegateType.DelegateInvokeMethod is { Parameters.Length: 2 } invoke
            && invoke.Parameters[0].Type.SpecialType == SpecialType.System_Object
            && IsEventArgsSymbol(invoke.Parameters[1].Type));

    private static bool IsSubscribedToEvent(AnonymousFunctionExpressionSyntax anonymous, SemanticModel model, CancellationToken ct)
    {
        SyntaxNode current = anonymous;
        while (true)
        {
            if (current.Parent is ParenthesizedExpressionSyntax parenthesized)
            {
                current = parenthesized;
            }
            else if (current.Parent is ArgumentSyntax { Parent: ArgumentListSyntax { Arguments.Count: 1, Parent: BaseObjectCreationExpressionSyntax creation } })
            {
                current = creation;
            }
            else
            {
                break;
            }
        }

        return current.Parent is AssignmentExpressionSyntax assignment
            && assignment.Right == current
            && assignment.Kind() is SyntaxKind.AddAssignmentExpression or SyntaxKind.SubtractAssignmentExpression
            && model.GetSymbolInfo(assignment.Left, ct).Symbol is IEventSymbol;
    }

    private static bool IsSubscribedMethod(
        SyntaxNode declaration,
        SyntaxNode root,
        SemanticModel model,
        ref HashSet<IMethodSymbol>? subscribedMethods,
        CancellationToken ct)
    {
        if (model.GetDeclaredSymbol(declaration, ct) is not IMethodSymbol method)
        {
            return false;
        }

        subscribedMethods ??= CollectSubscribedMethods(root, model, ct);
        return subscribedMethods.Contains(method.OriginalDefinition);
    }

    private static HashSet<IMethodSymbol> CollectSubscribedMethods(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        var methods = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
        foreach (var assignment in root.DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            if (assignment.Kind() is not (SyntaxKind.AddAssignmentExpression or SyntaxKind.SubtractAssignmentExpression)
                || model.GetSymbolInfo(assignment.Left, ct).Symbol is not IEventSymbol)
            {
                continue;
            }

            var target = UnwrapDelegateTarget(assignment.Right);
            var info = model.GetSymbolInfo(target, ct);
            if (info.Symbol is IMethodSymbol symbol)
            {
                methods.Add(symbol.OriginalDefinition);
            }
            else
            {
                foreach (var candidate in info.CandidateSymbols.OfType<IMethodSymbol>())
                {
                    methods.Add(candidate.OriginalDefinition);
                }
            }
        }

        return methods;
    }

    private static ExpressionSyntax UnwrapDelegateTarget(ExpressionSyntax expression)
    {
        while (true)
        {
            if (expression is ParenthesizedExpressionSyntax parenthesized)
            {
                expression = parenthesized.Expression;
            }
            else if (expression is BaseObjectCreationExpressionSyntax { ArgumentList.Arguments.Count: 1 } creation)
            {
                expression = creation.ArgumentList.Arguments[0].Expression;
            }
            else
            {
                return expression;
            }
        }
    }

    private static string? WrittenTypeName(TypeSyntax type) => type switch
    {
        NullableTypeSyntax n => WrittenTypeName(n.ElementType),
        IdentifierNameSyntax id => id.Identifier.ValueText,
        GenericNameSyntax g => g.Identifier.ValueText,
        QualifiedNameSyntax q => q.Right.Identifier.ValueText,
        AliasQualifiedNameSyntax a => a.Name.Identifier.ValueText,
        _ => null,
    };
}
