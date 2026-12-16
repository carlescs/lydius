using Lydius.Analyzers.Java.Syntax;

namespace Lydius.Rules.Java;

/// <summary>
/// Whether a value comes from an HTTP request: the servlet request's parameters, headers, query string and path
/// (<c>request.getParameter("f")</c>), and handler parameters bound to the request by Spring (<c>@RequestParam</c>,
/// <c>@PathVariable</c>, <c>@RequestHeader</c>, <c>@CookieValue</c>, <c>@RequestBody</c>, and plain <c>String</c>
/// parameters of mapped methods) or JAX-RS (<c>@QueryParam</c>, <c>@PathParam</c>…). The value is followed through
/// local variables, concatenation, and calls that keep it (<c>trim</c>, <c>Paths.get</c>, <c>new File</c>,
/// <c>URI.create</c>…). Other calls hide its origin: they may check it (<c>FilenameUtils.getName</c> keeps only the
/// file name).
/// </summary>
internal static class RequestData
{
    private const int MaxDepth = 6;

    private static readonly string[] RequestTypes =
    [
        "javax.servlet.http.HttpServletRequest", "jakarta.servlet.http.HttpServletRequest",
        "javax.servlet.ServletRequest", "jakarta.servlet.ServletRequest",
        "org.springframework.web.context.request.WebRequest", "org.springframework.web.context.request.NativeWebRequest",
    ];

    /// <summary>What a request hands over as text.</summary>
    private static readonly HashSet<string> RequestReads = new(StringComparer.Ordinal)
    {
        "getParameter", "getParameterValues", "getHeader", "getHeaders", "getQueryString", "getPathInfo",
        "getRequestURI", "getRequestURL", "getServletPath", "getPathTranslated",
    };

    /// <summary>Annotations that bind a handler parameter to the request (Spring MVC, JAX-RS).</summary>
    private static readonly HashSet<string> BindingAnnotations = new(StringComparer.Ordinal)
    {
        "RequestParam", "PathVariable", "RequestHeader", "CookieValue", "RequestBody", "RequestPart", "MatrixVariable",
        "QueryParam", "PathParam", "HeaderParam", "FormParam", "CookieParam", "MatrixParam",
    };

    /// <summary>Spring's request-mapping annotations: their methods' plain <c>String</c> parameters are request parameters.</summary>
    private static readonly HashSet<string> MappingAnnotations = new(StringComparer.Ordinal)
    {
        "RequestMapping", "GetMapping", "PostMapping", "PutMapping", "DeleteMapping", "PatchMapping",
    };

    /// <summary>Instance calls that hand back their receiver, changed but still holding it.</summary>
    private static readonly HashSet<string> KeepsReceiver = new(StringComparer.Ordinal)
    {
        "trim", "strip", "toLowerCase", "toUpperCase", "toString", "formatted", "normalize", "toPath", "toFile",
        "toAbsolutePath", "getAbsolutePath", "getAbsoluteFile", "getCanonicalPath", "getCanonicalFile", "toURL", "toURI",
        "build", "toUriString", "encode", "expand",
    };

    /// <summary>Instance calls that join their arguments to the receiver.</summary>
    private static readonly HashSet<string> JoinsArguments = new(StringComparer.Ordinal)
    {
        "concat", "resolve", "resolveSibling", "append",
    };

    /// <summary>Static calls that build their result from their arguments, by the class they are called on.</summary>
    private static readonly Dictionary<string, string[]> StaticBuilders = new(StringComparer.Ordinal)
    {
        ["Paths"] = ["get"],
        ["Path"] = ["of"],
        ["URI"] = ["create"],
        ["String"] = ["valueOf", "format", "join"],
        ["URLDecoder"] = ["decode"],
        ["UriComponentsBuilder"] = ["fromUriString", "fromHttpUrl", "fromPath"],
    };

    /// <summary>Types whose constructors keep the origin of their arguments.</summary>
    private static readonly HashSet<string> PassThroughTypes = new(StringComparer.Ordinal)
    {
        "File", "URL", "URI", "String", "StringBuilder", "StringBuffer",
    };

    public static bool Contains(JavaNode expression) => Contains(expression, 0);

    private static bool Contains(JavaNode expression, int depth)
    {
        expression = JavaSyntaxTree.Unwrap(expression);
        if (depth > MaxDepth)
        {
            return false;
        }

        return expression.Kind switch
        {
            "identifier" => IsBoundParameter(expression) || Code.Values(expression).Any(v => Contains(v, depth + 1)),
            "method_invocation" => IsRequestRead(expression) || PassesThrough(expression, depth),
            "object_creation_expression" => PassThroughTypes.Contains(SimpleName(expression.Field("type"))) && AnyArgument(expression, depth),
            "binary_expression" => expression.NamedChildren.Any(side => Contains(side, depth + 1)),
            "ternary_expression" => expression.Fields("consequence").Concat(expression.Fields("alternative")).Any(b => Contains(b, depth + 1)),
            "assignment_expression" => expression.Field("right") is { } right && Contains(right, depth + 1),
            "array_access" => expression.Field("array") is { } array && Contains(array, depth + 1),
            _ => false,
        };
    }

    private static bool PassesThrough(JavaNode call, int depth)
    {
        if (JavaSyntaxTree.MethodName(call) is not { } name || JavaSyntaxTree.Receiver(call) is not { } receiver)
        {
            return false;
        }

        if (receiver.Kind == "identifier" && StaticBuilders.TryGetValue(receiver.Text, out var builders))
        {
            return builders.Contains(name) && AnyArgument(call, depth);
        }

        return (KeepsReceiver.Contains(name) || JoinsArguments.Contains(name)) && Contains(receiver, depth + 1)
            || JoinsArguments.Contains(name) && AnyArgument(call, depth);
    }

    private static bool AnyArgument(JavaNode call, int depth) => JavaSyntaxTree.Arguments(call).Any(a => Contains(a, depth + 1));

    /// <summary><c>request.getParameter(…)</c> and the like, on a variable, parameter or field declared as a request.</summary>
    private static bool IsRequestRead(JavaNode call) =>
        JavaSyntaxTree.MethodName(call) is { } name && RequestReads.Contains(name)
            && JavaSyntaxTree.Receiver(call) is { Kind: "identifier" } receiver
            && call.Tree.IsAnyType(Code.DeclaredType(receiver), RequestTypes);

    /// <summary>A parameter of the enclosing method that the framework fills from the request.</summary>
    private static bool IsBoundParameter(JavaNode identifier)
    {
        if (Code.EnclosingMethod(identifier) is not { } method || method.Field("parameters") is not { } parameters)
        {
            return false;
        }

        var parameter = parameters.NamedChildren.FirstOrDefault(p => p.Kind == "formal_parameter" && p.Field("name")?.Text == identifier.Text);
        if (parameter is null)
        {
            return false;
        }

        var annotations = Annotations(parameter).ToList();
        if (annotations.Any(BindingAnnotations.Contains))
        {
            return true;
        }

        // Spring binds a plain String parameter of a mapped method to the request parameter of that name.
        return annotations.Count == 0 && parameter.Field("type") is { Text: "String" or "String[]" } && Annotations(method).Any(MappingAnnotations.Contains);
    }

    /// <summary>The simple names of the annotations on a declaration.</summary>
    private static IEnumerable<string> Annotations(JavaNode declaration) =>
        declaration.NamedChildren.Where(c => c.Kind == "modifiers")
            .SelectMany(m => m.NamedChildren)
            .Where(a => a.Kind is "annotation" or "marker_annotation")
            .Select(a => SimpleName(a.Field("name")));

    private static string SimpleName(JavaNode? name) =>
        name is null ? string.Empty : JavaSyntaxTree.TypeName(name)?.Split('.')[^1] ?? string.Empty;
}
