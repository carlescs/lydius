using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Syntax;

namespace Lydius.Rules.Go;

/// <summary>
/// Whether a value comes from an HTTP request: <c>net/http</c>, gorilla/mux, chi, httprouter, gin, echo and fiber. Followed
/// through the variables of the function, the functions of <c>strings</c>, <c>fmt</c>, <c>path</c> and others that keep the
/// text, and structs decoded from the body. A value that goes through another function is not followed: that function may
/// check it.
/// </summary>
internal static partial class RequestData
{
    private const int MaxDepth = 6;

    private static readonly HashSet<string> RequestMethods = new(StringComparer.Ordinal) { "FormValue", "PostFormValue", "PathValue", "Cookie", "Cookies", "UserAgent", "Referer", "FormFile" };

    /// <summary>Methods of the context of gin, echo and fiber that read the request.</summary>
    private static readonly HashSet<string> ContextMethods = new(StringComparer.Ordinal)
    {
        "Query", "DefaultQuery", "GetQuery", "QueryArray", "Param", "Params", "PostForm", "DefaultPostForm", "GetPostForm", "GetHeader", "QueryParam", "QueryParams", "FormValue", "GetRawData", "Queries", "Body", "BodyRaw",
    };

    private static readonly HashSet<string> RequestFields = new(StringComparer.Ordinal) { "URL", "Header", "Form", "PostForm", "MultipartForm", "Body", "Host", "RequestURI" };

    /// <summary>Methods that fill the variable they are given a pointer to with the body or the query.</summary>
    private static readonly HashSet<string> BindMethods = new(StringComparer.Ordinal) { "Bind", "BindJSON", "BindQuery", "BindUri", "ShouldBind", "ShouldBindJSON", "ShouldBindQuery", "ShouldBindUri", "BodyParser", "QueryParser" };

    private static readonly HashSet<string> Contexts = new(StringComparer.Ordinal)
    {
        "github.com/gin-gonic/gin.Context", "github.com/labstack/echo/v4.Context", "github.com/labstack/echo/v5.Context", "github.com/labstack/echo.Context", "github.com/gofiber/fiber/v2.Ctx", "github.com/gofiber/fiber/v3.Ctx",
    };

    /// <summary>Functions whose result holds the text of their arguments.</summary>
    private static readonly HashSet<string> Keeping = new(StringComparer.Ordinal)
    {
        "fmt.Sprintf", "fmt.Sprint", "fmt.Sprintln", "path.Join", "path/filepath.Join", "path.Clean", "path/filepath.Clean", "path/filepath.FromSlash", "path/filepath.Abs", "net/url.Parse", "net/url.QueryUnescape",
        "net/url.PathUnescape", "io.ReadAll", "io/ioutil.ReadAll", "io.LimitReader", "bufio.NewReader", "bytes.NewReader", "bytes.NewBuffer", "encoding/json.NewDecoder", "encoding/base64.NewDecoder", "net/http.MaxBytesReader", "github.com/gorilla/mux.Vars",
        "github.com/go-chi/chi/v5.URLParam", "github.com/go-chi/chi.URLParam",
    };

    /// <summary>Whether the expression holds text from the request.</summary>
    /// <param name="withUrl">
    /// Whether the address that was asked for counts (<c>r.Host</c>, <c>r.URL.Path</c>, <c>r.RequestURI</c>). Not for
    /// redirects: nobody can change these in the link that another person follows, other than by linking elsewhere.
    /// </param>
    public static bool IsIn(GoNode? expression, bool withUrl = true) => expression is not null && IsIn(expression, withUrl, 0);

    /// <summary>
    /// Whether the function that holds the node checks a value: it asks for a prefix, compares it with a list, or calls a
    /// function named after a check. Which value is not followed; a rule prefers missing a case to reporting a checked one.
    /// </summary>
    public static bool IsChecked(GoNode node, GoNode value)
    {
        if (G.Declaration(node) is not { } function || Names(value) is not { Count: > 0 } names)
        {
            return false;
        }

        return function.Descendants("call_expression").Any(call => call.EndIndex <= node.StartIndex && Check().IsMatch(G.Name(call)) && call.Descendants("identifier").Any(i => names.Contains(i.Text)))
            || function.Descendants("index_expression").Any(index => index.EndIndex <= node.StartIndex && index.Field("index") is { } key && key.Descendants("identifier").Append(key).Any(i => names.Contains(i.Text)))
            || function.Descendants("expression_switch_statement").Any(s => s.StartIndex <= node.StartIndex && s.Field("value") is { } key && names.Contains(key.Text));
    }

    /// <summary>The variables that an expression is made of, and those that they are made of.</summary>
    private static HashSet<string> Names(GoNode value)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Queue<GoNode>(value.Descendants("identifier").Append(value).Where(n => n.Kind == "identifier"));
        while (pending.TryDequeue(out var name))
        {
            if (names.Count < 20 && !name.Tree.Imports.ContainsKey(name.Text) && !G.TypeOf(name).IsRequest() && names.Add(name.Text))
            {
                foreach (var source in G.Values(name).SelectMany(v => v.Descendants("identifier").Append(v)).Where(n => n.Kind == "identifier"))
                {
                    pending.Enqueue(source);
                }
            }
        }

        return names;
    }

    private static bool IsRequest(this string? type) => type is "net/http.Request" || type is not null && Contexts.Contains(type);

    private static bool IsIn(GoNode node, bool withUrl, int depth)
    {
        if (depth > MaxDepth)
        {
            return false;
        }

        node = G.Unwrap(node);
        return node.Kind switch
        {
            "identifier" => IsVariableIn(node, withUrl, depth),
            "binary_expression" => G.Op(node) == "+" && (IsIn(node.Field("left")!, withUrl, depth + 1) || IsIn(node.Field("right")!, withUrl, depth + 1)),
            "index_expression" or "slice_expression" or "selector_expression" => IsPartIn(node, withUrl, depth),
            "call_expression" => IsCallIn(node, withUrl, depth),
            "composite_literal" => (node.Field("body")?.NamedChildren ?? []).Any(e => e.Kind == "literal_element" && e.NamedChildren.FirstOrDefault() is { } value && IsIn(value, withUrl, depth + 1)),
            _ => false,
        };
    }

    private static bool IsVariableIn(GoNode name, bool withUrl, int depth) =>
        G.Values(name).Any(v => !v.Descendants().Append(v).Any(d => d.Equals(name)) && IsIn(v, withUrl, depth + 1)) || IsFilled(name, withUrl, depth);

    /// <summary><c>json.NewDecoder(r.Body).Decode(&amp;input)</c>, <c>json.Unmarshal(body, &amp;input)</c>, <c>c.ShouldBind(&amp;input)</c>.</summary>
    private static bool IsFilled(GoNode name, bool withUrl, int depth) => G.Function(name) is { } function && function.Descendants("call_expression").Any(call =>
        call.EndIndex <= name.StartIndex && G.Args(call) is [.., { Kind: "unary_expression" } target] && G.Op(target) == "&" && target.Field("operand")?.Text == name.Text
        && (G.Name(call) == "Decode" && G.Receiver(call) is { } decoder && IsIn(decoder, withUrl, depth + 1)
            || G.Name(call) == "Unmarshal" && G.Arg(call, 0) is { } body && IsIn(body, withUrl, depth + 1)
            || BindMethods.Contains(G.Name(call)) && G.TypeOf(G.Receiver(call)).IsRequest()));

    private static bool IsPartIn(GoNode node, bool withUrl, int depth)
    {
        if (node.Field("operand") is not { } operand)
        {
            return false;
        }

        if (node.Kind == "selector_expression" && G.TypeOf(operand) == "net/http.Request")
        {
            var field = node.Field("field")!.Text;
            return RequestFields.Contains(field) && (withUrl || field is not ("Host" or "RequestURI" or "URL"));
        }

        // The parts of r.URL are the address that was asked for; r.URL.Query() is a call.
        if (!withUrl && operand is { Kind: "selector_expression" } url && url.Field("field")?.Text == "URL")
        {
            return false;
        }

        return IsIn(operand, withUrl, depth + 1);
    }

    private static bool IsCallIn(GoNode call, bool withUrl, int depth)
    {
        if (G.Called(call) is { } called)
        {
            return KeepsText(called) && (ReadsPathParameter(called) || IsAnyArgumentIn(call, withUrl, depth));
        }

        return G.Receiver(call) is { } receiver
            ? IsMethodIn(call, receiver, withUrl, depth)
            : G.Name(call) == "append" && IsAnyArgumentIn(call, withUrl, depth);
    }

    private static bool IsAnyArgumentIn(GoNode call, bool withUrl, int depth) => G.Args(call).Any(a => IsIn(a, withUrl, depth + 1));

    private static bool KeepsText(string function) => Keeping.Contains(function)
        || (function.StartsWith("strings.", StringComparison.Ordinal) && function is not ("strings.Contains" or "strings.HasPrefix" or "strings.HasSuffix" or "strings.Index" or "strings.EqualFold" or "strings.Count"));

    /// <summary><c>mux.Vars(r)</c> and <c>chi.URLParam(r, "id")</c>.</summary>
    private static bool ReadsPathParameter(string function) => function.EndsWith("/mux.Vars", StringComparison.Ordinal)
        || (function.Contains("chi", StringComparison.Ordinal) && function.EndsWith("URLParam", StringComparison.Ordinal));

    private static bool IsMethodIn(GoNode call, GoNode receiver, bool withUrl, int depth)
    {
        var type = G.TypeOf(receiver);
        var method = G.Name(call);
        if (type == "net/http.Request")
        {
            return RequestMethods.Contains(method);
        }

        if (type.IsRequest())
        {
            return ContextMethods.Contains(method);
        }

        // httprouter's parameters, and what is read of the query, headers and forms: r.URL.Query().Get("id").
        return type == "github.com/julienschmidt/httprouter.Params" && method == "ByName"
            || method == "Query" && receiver is { Kind: "selector_expression" } url && url.Field("field")?.Text == "URL" && G.TypeOf(url.Field("operand")) == "net/http.Request"
            || method is "Get" or "Values" or "String" or "Bytes" or "Text" or "EscapedPath" or "Encode" && IsIn(receiver, withUrl, depth + 1);
    }

    [GeneratedRegex("(?i)^(?:HasPrefix|HasSuffix|IsLocal|Contains|ContainsAny|Rel|MatchString|Match|Localize)$|valid|allow|safe|check|sanit|verif|permit|trusted|whitelist|inside|within", RegexOptions.CultureInvariant)]
    private static partial Regex Check();
}
