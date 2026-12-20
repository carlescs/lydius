using System.Runtime.CompilerServices;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Endpoints that say nothing about who may call them (CWE-862), in apps that use authorization: controller actions
/// and Razor pages without <c>[Authorize]</c> or <c>[AllowAnonymous]</c> (on the action, the class or a base class), and
/// Minimal API endpoints without <c>RequireAuthorization()</c> or <c>AllowAnonymous()</c> on the endpoint or a group it
/// is mapped on. A forgotten attribute leaves an admin action open to anyone.
/// <para>
/// What the app sets by default counts, read from the whole compilation (Program.cs is usually another file): a
/// fallback policy (<c>FallbackPolicy = …</c>, <c>SetFallbackPolicy(…)</c>) protects every endpoint, so nothing is
/// reported; a global <c>AuthorizeFilter</c> or <c>MapControllers().RequireAuthorization()</c> protects controllers;
/// <c>MapRazorPages().RequireAuthorization()</c> and <c>AuthorizeFolder</c>/<c>AuthorizePage</c> conventions protect
/// pages. Groups are followed through locals and through the extension methods that map onto them
/// (<c>app.MapGroup("/admin").RequireAuthorization().MapAdminEndpoints()</c>). Apps that never set up authentication
/// or authorization are left alone: they are public on purpose, or protect themselves some other way.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/missing-authorization",
    FindingKind.Sast,
    "Endpoint without authorization",
    Severity.Medium,
    "Controller actions, Razor pages and Minimal API endpoints with neither [Authorize]/RequireAuthorization nor [AllowAnonymous]/AllowAnonymous, when no fallback policy or global filter protects them.",
    HelpUri = "https://cwe.mitre.org/data/definitions/862.html",
    Group = "Authentication and sessions",
    IsSecurityHotspot = true)]
public sealed class MissingAuthorizationRule : ICSharpRule
{
    private static readonly ConditionalWeakTable<Compilation, AppDefaults> Defaults = [];

    private static readonly ConditionalWeakTable<Compilation, CallIndex> Indexes = [];

    private static readonly HashSet<string> MapMethods = new(StringComparer.Ordinal)
    {
        "MapGet", "MapPost", "MapPut", "MapDelete", "MapPatch", "MapMethods", "Map", "MapFallback",
    };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        var defaults = Defaults.GetValue(model.Compilation, c => AppDefaults.Read(c, ct));
        if (!defaults.UsesAuthorization || defaults.HasFallbackPolicy)
        {
            yield break;
        }

        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            switch (node)
            {
                case ClassDeclarationSyntax type when !type.Modifiers.Any(SyntaxKind.AbstractKeyword) && !type.Modifiers.Any(SyntaxKind.StaticKeyword)
                    && WebEndpoint.IsControllerOrPageType(type, model, ct):
                    foreach (var match in Controller(type, model, defaults, ct))
                    {
                        yield return match;
                    }

                    break;

                case InvocationExpressionSyntax invocation when Endpoint(invocation, model, ct) is { } match:
                    yield return match;
                    break;
            }
        }
    }

    private static IEnumerable<RuleMatch> Controller(ClassDeclarationSyntax type, SemanticModel model, AppDefaults defaults, CancellationToken ct)
    {
        var symbol = model.GetDeclaredSymbol(type, ct) as INamedTypeSymbol;
        var isPage = IsPage(type, symbol);
        if ((isPage ? defaults.PagesProtected : defaults.ControllersProtected) || ClassAccess(type, symbol, model, ct) != Access.None
            || WebEndpoint.HasAttribute(type.AttributeLists, "NonController", "NonControllerAttribute"))
        {
            yield break;
        }

        var anchor = (SyntaxNode?)type.BaseList ?? type.AttributeLists.FirstOrDefault();
        if (anchor is null)
        {
            yield break;
        }

        if (isPage)
        {
            yield return new RuleMatch(anchor, $"The page {type.Identifier.ValueText} has neither [Authorize] nor [AllowAnonymous], and no convention or fallback policy protects pages, so anyone can open it (CWE-862). Add [Authorize], or [AllowAnonymous] if it is public on purpose.");
            yield break;
        }

        var actions = type.Members.OfType<MethodDeclarationSyntax>().Where(IsAction).ToList();
        var open = actions.Where(a => MemberAccess(a.AttributeLists, model, ct) == Access.None).ToList();
        if (open.Count == 0)
        {
            yield break;
        }

        if (open.Count == actions.Count)
        {
            yield return new RuleMatch(anchor, $"{type.Identifier.ValueText} and its {actions.Count} action(s) have neither [Authorize] nor [AllowAnonymous], and no global filter or fallback policy protects controllers, so anyone can call them (CWE-862). Add [Authorize] to the class, or [AllowAnonymous] to what is public on purpose.");
            yield break;
        }

        foreach (var action in open)
        {
            yield return new RuleMatch(action.ParameterList, $"The action {action.Identifier.ValueText} has neither [Authorize] nor [AllowAnonymous], unlike other actions of {type.Identifier.ValueText}, so anyone can call it (CWE-862). Add [Authorize], or [AllowAnonymous] if it is public on purpose.");
        }
    }

    private static bool IsPage(ClassDeclarationSyntax type, INamedTypeSymbol? symbol) =>
        TypeRef.SelfAndBases(symbol).Any(t => t.Name == "PageModel")
        || type.BaseList?.Types.Any(b => TypeRef.FromSyntax(b.Type) is { Name: "PageModel" }) == true;

    private static bool IsAction(MethodDeclarationSyntax method) =>
        method.Modifiers.Any(SyntaxKind.PublicKeyword)
        && !method.Modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword) || m.IsKind(SyntaxKind.AbstractKeyword) || m.IsKind(SyntaxKind.OverrideKeyword))
        && method.TypeParameterList is null
        && !WebEndpoint.HasAttribute(method.AttributeLists, "NonAction", "NonActionAttribute");

    private enum Access
    {
        None,
        Protected,
        Anonymous,
    }

    /// <summary>The class's attributes, then its base classes' (resolved, or declared in this compilation).</summary>
    private static Access ClassAccess(ClassDeclarationSyntax type, INamedTypeSymbol? symbol, SemanticModel model, CancellationToken ct)
    {
        var own = MemberAccess(type.AttributeLists, model, ct);
        if (own != Access.None || symbol is null)
        {
            return own;
        }

        for (var current = symbol.BaseType; current is not null; current = current.BaseType)
        {
            foreach (var attribute in current.GetAttributes())
            {
                var access = AccessOf(attribute.AttributeClass?.Name, attribute.AttributeClass);
                if (access != Access.None)
                {
                    return access;
                }
            }
        }

        return Access.None;
    }

    private static Access MemberAccess(SyntaxList<AttributeListSyntax> lists, SemanticModel model, CancellationToken ct)
    {
        var result = Access.None;
        foreach (var attribute in lists.SelectMany(l => l.Attributes))
        {
            var type = model.GetSymbolInfo(attribute, ct).Symbol?.ContainingType;
            var access = AccessOf(TypeRef.FromSyntax(attribute.Name)?.Name, type);
            if (access == Access.Protected)
            {
                return access;
            }

            result = access == Access.Anonymous ? access : result;
        }

        return result;
    }

    /// <summary>
    /// <c>[Authorize]</c> and attributes built on it or on an authorization filter, or named for one (<c>[ApiKeyAuth]</c>);
    /// <c>[AllowAnonymous]</c>.
    /// </summary>
    private static Access AccessOf(string? name, INamedTypeSymbol? type)
    {
        if (name is null)
        {
            return Access.None;
        }

        var names = TypeRef.SelfAndBases(type).Select(t => t.Name).Append(name).ToList();
        if (names.Any(n => n is "AllowAnonymous" or "AllowAnonymousAttribute" or "IAllowAnonymous"))
        {
            return Access.Anonymous;
        }

        return names.Any(n => n.Contains("Auth", StringComparison.Ordinal)) ? Access.Protected : Access.None;
    }

    /// <summary><c>x.MapGet(…)</c> whose endpoint, handler and group say nothing about authorization.</summary>
    private static RuleMatch? Endpoint(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        // A route pattern comes first: mapper.Map(source, target) is AutoMapper, not an endpoint.
        if (invocation.Expression is not MemberAccessExpressionSyntax { Name: IdentifierNameSyntax { Identifier.ValueText: var name }, Expression: var builder }
            || !MapMethods.Contains(name) || invocation.ArgumentList.Arguments.Count < 2
            || model.GetConstantValue(invocation.ArgumentList.Arguments[0].Expression, ct) is not { HasValue: true, Value: string })
        {
            return null;
        }

        if (Conventions(invocation) != Access.None || HandlerAccess(invocation.ArgumentList.Arguments[^1].Expression, model, ct) != Access.None)
        {
            return null;
        }

        if (Groups.Of(builder, model, 0, ct) != Access.None)
        {
            return null;
        }

        var route = invocation.ArgumentList.Arguments[0].Expression is LiteralExpressionSyntax literal ? $" {literal.Token.ValueText}" : string.Empty;
        return new RuleMatch(invocation, $"The endpoint {name}{route} has neither RequireAuthorization() nor AllowAnonymous(), on itself or a group it is mapped on, and no fallback policy protects endpoints, so anyone can call it (CWE-862). Add RequireAuthorization(), or AllowAnonymous() if it is public on purpose.");
    }

    /// <summary>What the calls chained after an endpoint or group say: <c>.RequireAuthorization()</c>, <c>.AllowAnonymous()</c>.</summary>
    private static Access Conventions(ExpressionSyntax mapped)
    {
        for (SyntaxNode current = mapped; current.Parent is MemberAccessExpressionSyntax access && access.Parent is InvocationExpressionSyntax next; current = next)
        {
            var access2 = ConventionAccess(access.Name.Identifier.ValueText, next);
            if (access2 != Access.None)
            {
                return access2;
            }
        }

        return Access.None;
    }

    private static Access ConventionAccess(string method, InvocationExpressionSyntax call) => method switch
    {
        "RequireAuthorization" => Access.Protected,
        "AllowAnonymous" => Access.Anonymous,
        "WithMetadata" when call.ArgumentList.ToString().Contains("AllowAnonymous", StringComparison.Ordinal) => Access.Anonymous,
        "WithMetadata" when call.ArgumentList.ToString().Contains("Authorize", StringComparison.Ordinal) => Access.Protected,
        _ => Access.None,
    };

    /// <summary>Attributes on the handler: a lambda's, or the method a method group names.</summary>
    private static Access HandlerAccess(ExpressionSyntax handler, SemanticModel model, CancellationToken ct)
    {
        switch (handler)
        {
            case LambdaExpressionSyntax lambda:
                return MemberAccess(lambda.AttributeLists, model, ct);

            case IdentifierNameSyntax or MemberAccessExpressionSyntax:
                var methods = model.GetSymbolInfo(handler, ct) switch
                {
                    { Symbol: IMethodSymbol m } => [m],
                    var info => info.CandidateSymbols.OfType<IMethodSymbol>().ToList(),
                };
                foreach (var syntax in methods.SelectMany(m => m.DeclaringSyntaxReferences).Select(r => r.GetSyntax(ct)).OfType<MethodDeclarationSyntax>())
                {
                    var access = MemberAccess(syntax.AttributeLists, model.Compilation.GetSemanticModel(syntax.SyntaxTree), ct);
                    if (access != Access.None)
                    {
                        return access;
                    }
                }

                // Unresolved method groups: a method of that name in this type.
                if (methods.Count == 0 && handler is IdentifierNameSyntax id && handler.FirstAncestorOrSelf<TypeDeclarationSyntax>() is { } owner)
                {
                    return owner.Members.OfType<MethodDeclarationSyntax>().Where(m => m.Identifier.ValueText == id.Identifier.ValueText)
                        .Select(m => MemberAccess(m.AttributeLists, model, ct)).FirstOrDefault(a => a != Access.None);
                }

                return Access.None;

            default:
                return Access.None;
        }
    }

    /// <summary>What the groups an endpoint is mapped on say, followed through locals, chains and the methods that take them.</summary>
    private static class Groups
    {
        private const int MaxDepth = 24;

        public static Access Of(ExpressionSyntax builder, SemanticModel model, int depth, CancellationToken ct)
        {
            if (depth > MaxDepth)
            {
                return Access.Protected; // Too deep to tell: say nothing.
            }

            while (builder is ParenthesizedExpressionSyntax p)
            {
                builder = p.Expression;
            }

            switch (builder)
            {
                case InvocationExpressionSyntax call when call.Expression is MemberAccessExpressionSyntax access:
                    var convention = ConventionAccess(access.Name.Identifier.ValueText, call);
                    return convention != Access.None ? convention : Of(access.Expression, model, depth + 1, ct);

                case IdentifierNameSyntax id:
                    return model.GetSymbolInfo(id, ct).Symbol switch
                    {
                        ILocalSymbol local => Local(local, id, model, depth, ct),
                        IParameterSymbol parameter => Parameter(parameter, model.Compilation, depth, ct),
                        INamedTypeSymbol or null => Access.None,
                        _ => Access.Protected, // A field or property: built elsewhere, say nothing.
                    };

                default:
                    return Access.None;
            }
        }

        /// <summary>A local: what it was given, and conventions called on it later (<c>group.RequireAuthorization();</c>).</summary>
        private static Access Local(ILocalSymbol local, IdentifierNameSyntax usage, SemanticModel model, int depth, CancellationToken ct)
        {
            // Top-level statements are members one by one: look at the whole file for them.
            var member = usage.FirstAncestorOrSelf<MemberDeclarationSyntax>();
            var scope = member is null or GlobalStatementSyntax ? usage.FirstAncestorOrSelf<CompilationUnitSyntax>() : (SyntaxNode)member;
            var later = scope?.DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Where(c => c.Expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax target } && target.Identifier.ValueText == local.Name)
                .Select(c => ConventionAccess(((MemberAccessExpressionSyntax)c.Expression).Name.Identifier.ValueText, c))
                .FirstOrDefault(a => a != Access.None) ?? Access.None;
            if (later != Access.None)
            {
                return later;
            }

            var values = StringFlow.Assignments(local, usage, model, ct).Select(v => Of(v, model, depth + 1, ct)).ToList();
            return values.Count > 0 ? Agree(values) : Access.None;
        }

        /// <summary>
        /// A parameter of the method that maps the endpoint: what every call of that method passes for it (by name, in the
        /// whole compilation). With no call found, the caller is out of sight: say nothing.
        /// </summary>
        private static Access Parameter(IParameterSymbol parameter, Compilation compilation, int depth, CancellationToken ct)
        {
            // The app itself is the root: no group, so nothing to inherit.
            if (parameter.Type.Name is "WebApplication" or "IApplicationBuilder")
            {
                return Access.None;
            }

            if (parameter.ContainingSymbol is not IMethodSymbol { MethodKind: MethodKind.Ordinary } method)
            {
                return Access.Protected;
            }

            var index = Indexes.GetValue(compilation, c => new CallIndex(c));
            if (index.Answers.TryGetValue(parameter, out var known))
            {
                return known;
            }

            var passed = new List<Access>();
            foreach (var call in index.Calls(method.Name))
            {
                if (Argument(call, method, parameter) is { } argument)
                {
                    passed.Add(Of(argument, compilation.GetSemanticModel(call.SyntaxTree), depth + 1, ct));
                }
            }

            var answer = passed.Count == 0 ? Access.Protected : Agree(passed);
            index.Answers.TryAdd(parameter, answer);
            return answer;
        }

        /// <summary>What a call passes for a parameter; for the <c>this</c> parameter of an extension method, its receiver.</summary>
        private static ExpressionSyntax? Argument(InvocationExpressionSyntax call, IMethodSymbol method, IParameterSymbol parameter)
        {
            if (!method.IsExtensionMethod || call.Expression is not MemberAccessExpressionSyntax { Expression: var receiver })
            {
                return CallTarget.FindArgument(call.ArgumentList, method, parameter.Name, parameter.Ordinal)?.Expression;
            }

            if (parameter.Ordinal == 0)
            {
                return receiver;
            }

            // Called as receiver.Method(…): the arguments start at the second parameter.
            var arguments = call.ArgumentList.Arguments;
            var named = arguments.FirstOrDefault(a => a.NameColon?.Name.Identifier.ValueText == parameter.Name);
            var index = parameter.Ordinal - 1;
            return named?.Expression ?? (index < arguments.Count && arguments[index].NameColon is null ? arguments[index].Expression : null);
        }

        /// <summary>The access every value agrees on: the first when none is unprotected, otherwise none.</summary>
        private static Access Agree(List<Access> values) => values.TrueForAll(v => v != Access.None) ? values[0] : Access.None;
    }

    /// <summary>The invocations of a compilation by the name they call, and what was found about parameters.</summary>
    private sealed class CallIndex(Compilation compilation)
    {
        private readonly Lazy<ILookup<string, InvocationExpressionSyntax>> byName = new(() => compilation.SyntaxTrees
            .SelectMany(t => t.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
            .Where(c => MemberAssignment.NameOf(c.Expression) is not null)
            .ToLookup(c => MemberAssignment.NameOf(c.Expression)!, StringComparer.Ordinal));

        public System.Collections.Concurrent.ConcurrentDictionary<IParameterSymbol, Access> Answers { get; } = new(SymbolEqualityComparer.Default);

        public IEnumerable<InvocationExpressionSyntax> Calls(string name) => byName.Value[name];
    }

    /// <summary>What the app turns on for every endpoint, read once per compilation.</summary>
    private sealed record AppDefaults(bool UsesAuthorization, bool HasFallbackPolicy, bool ControllersProtected, bool PagesProtected)
    {
        private static readonly HashSet<string> AuthSetup = new(StringComparer.Ordinal)
        {
            "AddAuthentication", "AddAuthorization", "AddAuthorizationBuilder", "AddIdentity", "AddDefaultIdentity", "AddIdentityCore",
            "AddMicrosoftIdentityWebApi", "AddMicrosoftIdentityWebApp", "AddJwtBearer", "RequireAuthorization",
        };

        private static readonly HashSet<string> ControllerRoutes = new(StringComparer.Ordinal)
        {
            "MapControllers", "MapControllerRoute", "MapDefaultControllerRoute", "MapAreaControllerRoute",
        };

        public static AppDefaults Read(Compilation compilation, CancellationToken ct)
        {
            bool uses = false, fallback = false, controllers = false, pages = false;
            foreach (var tree in compilation.SyntaxTrees)
            {
                foreach (var node in tree.GetRoot(ct).DescendantNodes())
                {
                    switch (node)
                    {
                        case InvocationExpressionSyntax call when MemberAssignment.NameOf(call.Expression) is { } name:
                            uses |= AuthSetup.Contains(name);
                            fallback |= name == "SetFallbackPolicy" && call.ArgumentList.Arguments is [var policy, ..] && !policy.Expression.IsKind(SyntaxKind.NullLiteralExpression);
                            controllers |= name == "Add" && call.ArgumentList.ToString().Contains("AuthorizeFilter", StringComparison.Ordinal)
                                || name == "RequireAuthorization" && ChainedOn(call, ControllerRoutes);
                            pages |= name is "AuthorizeFolder" or "AuthorizePage" or "AuthorizeAreaFolder" or "AuthorizeAreaPage"
                                || name == "RequireAuthorization" && ChainedOn(call, ["MapRazorPages"]);
                            break;

                        case AssignmentExpressionSyntax { Left: var left, Right: var right } when MemberAssignment.NameOf(left) == "FallbackPolicy":
                            fallback |= !right.IsKind(SyntaxKind.NullLiteralExpression);
                            break;

                        case AttributeSyntax attribute when TypeRef.FromSyntax(attribute.Name)?.Name is "Authorize" or "AuthorizeAttribute":
                            uses = true;
                            break;
                    }
                }
            }

            return new AppDefaults(uses, fallback, controllers, pages);
        }

        /// <summary>Whether <c>.RequireAuthorization()</c> follows one of <paramref name="names"/> in its chain.</summary>
        private static bool ChainedOn(InvocationExpressionSyntax call, IEnumerable<string> names)
        {
            for (var receiver = (call.Expression as MemberAccessExpressionSyntax)?.Expression; receiver is InvocationExpressionSyntax inner;
                 receiver = (inner.Expression as MemberAccessExpressionSyntax)?.Expression)
            {
                if (MemberAssignment.NameOf(inner.Expression) is { } name && names.Contains(name))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
