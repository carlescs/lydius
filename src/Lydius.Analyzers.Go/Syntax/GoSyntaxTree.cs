namespace Lydius.Analyzers.Go.Syntax;

/// <summary>
/// One parsed Go file (tree-sitter: syntax only, no module cache and no types; ADR 0088). Rules tell what a qualified name
/// refers to with <see cref="Resolve"/>, which follows the file's imports: <c>md5.New</c> is <c>crypto/md5.New</c>, also
/// when the import has another name.
/// </summary>
public sealed class GoSyntaxTree : IDisposable
{
    private readonly TreeSitter.Language language;
    private readonly TreeSitter.Parser parser;
    private readonly TreeSitter.Tree tree;
    private Dictionary<string, List<GoNode>>? nodesByKind;
    private Dictionary<string, string>? imports;
    private ILookup<string, GoNode>? packageNamedVariables;

    private GoSyntaxTree(string text, string path)
    {
        Text = text;
        FilePath = path;
        language = new TreeSitter.Language("Go");
        parser = new TreeSitter.Parser(language);
        tree = parser.Parse(text) ?? throw new InvalidOperationException("tree-sitter returned no tree.");
        Root = new GoNode(this, tree.RootNode);
    }

    public string Text { get; }

    /// <summary>The file's path relative to the workspace.</summary>
    public string FilePath { get; }

    public GoNode Root { get; }

    /// <summary>Whether it is a test file (<c>*_test.go</c>), which <c>go build</c> leaves out.</summary>
    public bool IsTest => FilePath.EndsWith("_test.go", StringComparison.OrdinalIgnoreCase);

    /// <summary>The package in the file's package clause; empty when it has none.</summary>
    public string Package => Root.NamedChildren.FirstOrDefault(c => c.Kind == "package_clause")?.NamedChildren.FirstOrDefault(c => c.Kind == "package_identifier")?.Text ?? string.Empty;

    /// <summary>
    /// The names of the imported packages in the file → their import paths. A package imported without a name gets the last
    /// part of its path, without a major version (<c>github.com/golang-jwt/jwt/v5</c> → <c>jwt</c>); blank and dot
    /// imports have no name.
    /// </summary>
    public IReadOnlyDictionary<string, string> Imports => imports ??= ReadImports();

    public static GoSyntaxTree Parse(string text, string path = "main.go") => new(text, path);

    /// <summary>Whether a file is Go source, by its extension.</summary>
    public static bool IsGoFile(string path) => string.Equals(Path.GetExtension(path), ".go", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// What a qualified name refers to: <c>crypto/md5.New</c> for <c>md5.New</c>, <c>net/http.Request</c> for the type
    /// <c>*http.Request</c>. Null for anything else: names of this package, and members of a variable that shares the name of
    /// an import.
    /// </summary>
    public string? Resolve(GoNode? name)
    {
        while (name is { Kind: "pointer_type" or "parenthesized_expression" or "generic_type" })
        {
            name = name.NamedChildren.FirstOrDefault();
        }

        var (package, member) = name switch
        {
            { Kind: "selector_expression" } when name.Field("operand") is { Kind: "identifier" } operand => (operand, name.Field("field")),
            { Kind: "qualified_type" } => (name.Field("package"), name.Field("name")),
            _ => (null, null),
        };
        return package is not null && member is not null && Imports.TryGetValue(package.Text, out var path) && !IsVariable(package)
            ? $"{path}.{member.Text}"
            : null;
    }

    /// <summary>
    /// The named nodes of the given kinds, in document order within each kind. The tree is walked once, however many
    /// rules ask (ADR 0079).
    /// </summary>
    public IEnumerable<GoNode> Nodes(params IReadOnlyList<string> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        if (nodesByKind is null)
        {
            nodesByKind = new Dictionary<string, List<GoNode>>(StringComparer.Ordinal) { [Root.Kind] = [Root] };
            foreach (var node in Root.Descendants())
            {
                if (!nodesByKind.TryGetValue(node.Kind, out var sameKind))
                {
                    nodesByKind[node.Kind] = sameKind = [];
                }

                sameKind.Add(node);
            }
        }

        return kinds.SelectMany(kind => nodesByKind.GetValueOrDefault(kind) ?? []);
    }

    public void Dispose()
    {
        tree.Dispose();
        parser.Dispose();
        language.Dispose();
    }

    /// <summary>The string that a literal holds, interpreted (<c>"a\n"</c>) or raw; null for anything else.</summary>
    public static string? StringValue(GoNode? expression)
    {
        while (expression is { Kind: "parenthesized_expression" })
        {
            expression = expression.NamedChildren.FirstOrDefault();
        }

        return expression?.Kind switch
        {
            "raw_string_literal" => expression.Text.Trim('`'),
            "interpreted_string_literal" => string.Concat(expression.NamedChildren.Select(p => p.Kind == "escape_sequence" ? Unescape(p.Text) : p.Text)),
            _ => null,
        };
    }

    /// <summary>A parameter or local variable with the name of a package hides it.</summary>
    private bool IsVariable(GoNode package)
    {
        var name = package.Text;
        packageNamedVariables ??= Nodes("short_var_declaration").SelectMany(d => d.Field("left")?.NamedChildren ?? [])
            .Concat(Nodes("parameter_declaration", "variadic_parameter_declaration", "var_spec").SelectMany(d => d.Fields("name")))
            .Where(n => Imports.ContainsKey(n.Text))
            .ToLookup(n => n.Text, StringComparer.Ordinal);
        return packageNamedVariables[name].Any(v => v.StartIndex < package.StartIndex && ScopeOf(v) is { } scope && scope.EndIndex >= package.EndIndex);
    }

    /// <summary>The function (for a parameter) or the block, <c>if</c>, <c>for</c> or <c>switch</c> that sees a variable; null for one of the package.</summary>
    private static GoNode? ScopeOf(GoNode variable)
    {
        if (variable.Parent?.Kind is "parameter_declaration" or "variadic_parameter_declaration")
        {
            return variable.Parent.Parent?.Parent;
        }

        return variable.Ancestors().FirstOrDefault(a => a.Kind is "block" or "if_statement" or "for_statement" or "expression_switch_statement"
            or "type_switch_statement" or "expression_case" or "default_case" or "type_case" or "communication_case");
    }

    private static string Unescape(string escape) => escape switch
    {
        @"\n" => "\n",
        @"\t" => "\t",
        @"\r" => "\r",
        @"\\" => @"\",
        "\\\"" => "\"",
        _ => escape,
    };

    private Dictionary<string, string> ReadImports()
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var spec in Nodes("import_spec"))
        {
            if (StringValue(spec.Field("path")) is not { Length: > 0 } path || spec.Field("name") is { Kind: "blank_identifier" or "dot" })
            {
                continue;
            }

            names.TryAdd(spec.Field("name")?.Text ?? DefaultName(path), path);
        }

        return names;
    }

    /// <summary><c>jwt</c> for <c>github.com/golang-jwt/jwt/v5</c>, <c>yaml</c> for <c>gopkg.in/yaml.v3</c>, <c>redis</c> for <c>github.com/x/go-redis</c>.</summary>
    internal static string DefaultName(string path)
    {
        var parts = path.Split('/');
        var last = parts[^1];
        if (parts.Length > 1 && last.Length > 1 && last[0] == 'v' && last.AsSpan(1).IndexOfAnyExceptInRange('0', '9') < 0)
        {
            last = parts[^2];
        }

        var version = last.LastIndexOf(".v", StringComparison.Ordinal);
        if (version > 0)
        {
            last = last[..version];
        }

        return last.StartsWith("go-", StringComparison.Ordinal) ? last[3..] : last;
    }
}
