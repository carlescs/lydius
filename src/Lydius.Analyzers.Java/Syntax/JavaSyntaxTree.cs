namespace Lydius.Analyzers.Java.Syntax;

/// <summary>
/// One parsed Java file (tree-sitter: syntax only, no classpath and no types; ADR 0073). Rules tell what a type name
/// refers to with <see cref="IsType"/>, which follows the file's package and imports, and what a statically imported
/// method is with <see cref="StaticImport"/>.
/// </summary>
public sealed class JavaSyntaxTree : IDisposable
{
    private readonly TreeSitter.Language language;
    private readonly TreeSitter.Parser parser;
    private readonly TreeSitter.Tree tree;
    private Dictionary<string, List<JavaNode>>? nodesByKind;
    private Imports? imports;

    private JavaSyntaxTree(string text)
    {
        Text = text;
        language = new TreeSitter.Language("Java");
        parser = new TreeSitter.Parser(language);
        tree = parser.Parse(text) ?? throw new InvalidOperationException("tree-sitter returned no tree.");
        Root = new JavaNode(this, tree.RootNode);
    }

    public string Text { get; }

    public JavaNode Root { get; }

    /// <summary>The file's package (<c>com.example.web</c>); empty for the default package.</summary>
    public string Package => ReadImports().Package;

    /// <summary>Single-type imports: simple name → qualified name (<c>MessageDigest</c> → <c>java.security.MessageDigest</c>).</summary>
    public IReadOnlyDictionary<string, string> TypeImports => ReadImports().Types;

    /// <summary>Packages imported whole (<c>import java.security.*;</c>).</summary>
    public IReadOnlyCollection<string> WildcardImports => ReadImports().Wildcards;

    public static JavaSyntaxTree Parse(string text) => new(text);

    /// <summary>Whether a file is Java source, by its extension.</summary>
    public static bool IsJavaFile(string path) => string.Equals(Path.GetExtension(path), ".java", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether a type (<c>MessageDigest</c>, <c>java.security.MessageDigest</c>, <c>List&lt;String&gt;</c>) or a name
    /// used as one (the <c>Runtime</c> of <c>Runtime.getRuntime()</c>) is <paramref name="qualifiedName"/>: written out
    /// in full, imported by name or with its package, in <c>java.lang</c>, or in the file's own package. A local class
    /// with the same simple name is not told apart: there are no scopes.
    /// </summary>
    public bool IsType(JavaNode? type, string qualifiedName)
    {
        ArgumentNullException.ThrowIfNull(qualifiedName);
        if (type is null || TypeName(type) is not { } name)
        {
            return false;
        }

        if (name == qualifiedName)
        {
            return true;
        }

        var dot = qualifiedName.LastIndexOf('.');
        var simple = qualifiedName[(dot + 1)..];
        var package = dot < 0 ? string.Empty : qualifiedName[..dot];
        if (name != simple)
        {
            return false;
        }

        if (TypeImports.TryGetValue(simple, out var imported))
        {
            return imported == qualifiedName;
        }

        return package == "java.lang" || package == Package || WildcardImports.Contains(package);
    }

    /// <summary>Whether <paramref name="type"/> is any of <paramref name="qualifiedNames"/>.</summary>
    public bool IsAnyType(JavaNode? type, params ReadOnlySpan<string> qualifiedNames)
    {
        foreach (var name in qualifiedNames)
        {
            if (IsType(type, name))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The qualified member a statically imported simple name refers to: <c>md5Hex</c> after
    /// <c>import static org.apache.commons.codec.digest.DigestUtils.md5Hex;</c> is
    /// <c>org.apache.commons.codec.digest.DigestUtils.md5Hex</c>; a static wildcard import gives the type's name and
    /// the member's. Null when the name is not statically imported.
    /// </summary>
    public string? StaticImport(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var read = ReadImports();
        if (read.StaticMembers.TryGetValue(name, out var member))
        {
            return member;
        }

        return read.StaticWildcards.Count == 1 ? $"{read.StaticWildcards.First()}.{name}" : null;
    }

    /// <summary>The types whose members are imported with <c>import static Type.*;</c>.</summary>
    public IReadOnlyCollection<string> StaticWildcardImports => ReadImports().StaticWildcards;

    /// <summary>
    /// The named nodes of the given kinds, in document order within each kind. The tree is walked once, however many
    /// rules ask (ADR 0079).
    /// </summary>
    public IEnumerable<JavaNode> Nodes(params IReadOnlyList<string> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        if (nodesByKind is null)
        {
            nodesByKind = new Dictionary<string, List<JavaNode>>(StringComparer.Ordinal) { [Root.Kind] = [Root] };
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

    /// <summary>A type's name as written, without type arguments, annotations or array brackets; null for primitive types.</summary>
    public static string? TypeName(JavaNode type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return type.Kind switch
        {
            "type_identifier" or "identifier" or "scoped_type_identifier" or "scoped_identifier" or "field_access"
                => string.Concat(type.Text.Where(c => !char.IsWhiteSpace(c))),
            "generic_type" or "array_type" or "annotated_type" => type.NamedChildren.FirstOrDefault(c => c.Kind is not ("annotation" or "marker_annotation")) is { } inner
                ? TypeName(inner)
                : null,
            _ => null,
        };
    }

    /// <summary>The expression inside parentheses and casts.</summary>
    public static JavaNode Unwrap(JavaNode expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        while (true)
        {
            var inner = expression.Kind switch
            {
                "parenthesized_expression" => expression.NamedChildren.FirstOrDefault(),
                "cast_expression" => expression.Field("value"),
                _ => null,
            };
            if (inner is null)
            {
                break;
            }

            expression = inner;
        }

        return expression;
    }

    /// <summary>The string a string literal or text block holds; null for anything else.</summary>
    public static string? StringValue(JavaNode expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        expression = Unwrap(expression);
        if (expression.Kind != "string_literal")
        {
            return null;
        }

        var parts = expression.NamedChildren.ToList();
        if (parts.Any(p => p.Kind == "string_interpolation"))
        {
            return null;
        }

        return string.Concat(parts.Select(p => p.Kind == "escape_sequence" ? Unescape(p.Text) : p.Text));
    }

    /// <summary>The method a call invokes, as written (<c>executeQuery</c>); null for anything but a method invocation.</summary>
    public static string? MethodName(JavaNode call) =>
        call is { Kind: "method_invocation" } ? call.Field("name")?.Text : null;

    /// <summary>The expression a method is called on (<c>stmt</c> in <c>stmt.executeQuery(sql)</c>); null for unqualified calls.</summary>
    public static JavaNode? Receiver(JavaNode call) =>
        call is { Kind: "method_invocation" } ? call.Field("object") : null;

    /// <summary>The arguments of a method invocation or an object creation.</summary>
    public static IReadOnlyList<JavaNode> Arguments(JavaNode call) =>
        call.Kind is "method_invocation" or "object_creation_expression" or "explicit_constructor_invocation"
            ? [.. call.Field("arguments")?.NamedChildren.Where(a => a.Kind is not ("line_comment" or "block_comment")) ?? []]
            : [];

    private Imports ReadImports()
    {
        if (imports is not null)
        {
            return imports;
        }

        var package = string.Empty;
        var types = new Dictionary<string, string>(StringComparer.Ordinal);
        var wildcards = new HashSet<string>(StringComparer.Ordinal);
        var staticMembers = new Dictionary<string, string>(StringComparer.Ordinal);
        var staticWildcards = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in Root.NamedChildren)
        {
            switch (node.Kind)
            {
                case "package_declaration" when node.NamedChildren.FirstOrDefault(c => c.Kind is "scoped_identifier" or "identifier") is { } name:
                    package = TypeName(name) ?? string.Empty;
                    break;

                case "import_declaration" when node.NamedChildren.FirstOrDefault(c => c.Kind is "scoped_identifier" or "identifier") is { } name
                    && TypeName(name) is { } imported:
                    var isStatic = node.Children.Any(c => c.Kind == "static");
                    var isWildcard = node.Children.Any(c => c.Kind == "asterisk");
                    var simple = imported[(imported.LastIndexOf('.') + 1)..];
                    switch (isStatic, isWildcard)
                    {
                        case (false, false):
                            types.TryAdd(simple, imported);
                            break;
                        case (false, true):
                            wildcards.Add(imported);
                            break;
                        case (true, false):
                            staticMembers.TryAdd(simple, imported);
                            break;
                        case (true, true):
                            staticWildcards.Add(imported);
                            break;
                    }

                    break;
            }
        }

        return imports = new Imports(package, types, wildcards, staticMembers, staticWildcards);
    }

    private static string Unescape(string escape) => escape switch
    {
        @"\n" => "\n",
        @"\t" => "\t",
        @"\r" => "\r",
        @"\0" => "\0",
        _ when escape.Length == 2 => escape[1..],
        _ => escape,
    };

    private sealed record Imports(
        string Package,
        Dictionary<string, string> Types,
        HashSet<string> Wildcards,
        Dictionary<string, string> StaticMembers,
        HashSet<string> StaticWildcards);
}
