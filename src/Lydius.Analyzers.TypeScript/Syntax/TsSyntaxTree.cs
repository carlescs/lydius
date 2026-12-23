namespace Lydius.Analyzers.TypeScript.Syntax;

/// <summary>The grammar a file is parsed with, chosen by its extension.</summary>
public enum TsDialect
{
    TypeScript,

    /// <summary>TypeScript with JSX (<c>.tsx</c>).</summary>
    Tsx,

    /// <summary>JavaScript, with JSX (<c>.js</c>, <c>.jsx</c>, <c>.mjs</c>, <c>.cjs</c>).</summary>
    JavaScript,
}

/// <summary>A value imported from a module: <c>import { exec } from 'child_process'</c> is (<c>child_process</c>, <c>exec</c>).</summary>
/// <param name="Module">The module specifier, without a <c>node:</c> prefix.</param>
/// <param name="Name">The exported name; <see cref="Namespace"/> for the whole module and <see cref="Default"/> for its default export.</param>
public sealed record ImportedName(string Module, string Name)
{
    /// <summary><c>import * as cp from …</c> and <c>const cp = require(…)</c>.</summary>
    public const string Namespace = "*";

    public const string Default = "default";
}

/// <summary>
/// One parsed TypeScript or JavaScript file (tree-sitter: syntax only, no types; ADR 0043). Rules resolve what a name
/// refers to with <see cref="Resolve"/>, which follows the file's imports and <c>require</c> calls.
/// </summary>
public sealed class TsSyntaxTree : IDisposable
{
    private readonly TreeSitter.Language language;
    private readonly TreeSitter.Parser parser;
    private readonly TreeSitter.Tree tree;
    private Dictionary<string, List<TsNode>>? nodesByKind;
    private Dictionary<string, ImportedName>? imports;

    private TsSyntaxTree(TsDialect dialect, string text)
    {
        Dialect = dialect;
        Text = text;
        language = new TreeSitter.Language(dialect switch
        {
            TsDialect.TypeScript => "TypeScript",
            TsDialect.Tsx => "TSX",
            _ => "JavaScript",
        });
        parser = new TreeSitter.Parser(language);
        tree = parser.Parse(text) ?? throw new InvalidOperationException("tree-sitter returned no tree.");
        Root = new TsNode(this, tree.RootNode);
    }

    public TsDialect Dialect { get; }

    public string Text { get; }

    public TsNode Root { get; }

    /// <summary>Local names bound by <c>import</c> declarations and <c>require(…)</c> calls at any level of the file.</summary>
    public IReadOnlyDictionary<string, ImportedName> Imports
    {
        get
        {
            if (imports is null)
            {
                // Published before it is filled: const exec = require('x').exec resolves through the imports read so far.
                imports = new Dictionary<string, ImportedName>(StringComparer.Ordinal);
                ReadImports(imports);
            }

            return imports;
        }
    }

    public static TsSyntaxTree Parse(string text, TsDialect dialect) => new(dialect, text);

    /// <summary>The dialect for a file name, or null when it is not TypeScript or JavaScript.</summary>
    public static TsDialect? DialectFor(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".ts" or ".mts" or ".cts" => TsDialect.TypeScript,
        ".tsx" => TsDialect.Tsx,
        ".js" or ".jsx" or ".mjs" or ".cjs" => TsDialect.JavaScript,
        _ => null,
    };

    /// <summary>
    /// What an expression refers to, when it comes from a module: <c>run</c> after <c>import { exec as run } from
    /// 'child_process'</c>, <c>cp.exec</c> after <c>import * as cp from 'node:child_process'</c> and
    /// <c>require('child_process').exec</c> all resolve to (<c>child_process</c>, <c>exec</c>). A local variable that
    /// shadows an import is not told apart: there are no scopes.
    /// </summary>
    public ImportedName? Resolve(TsNode expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        expression = Unwrap(expression);
        switch (expression.Kind)
        {
            case "identifier":
                return Imports.GetValueOrDefault(expression.Text);

            case "call_expression" when RequiredModule(expression) is { } module:
                return new ImportedName(module, ImportedName.Namespace);

            case "member_expression" when expression.Field("object") is { } target && expression.Field("property") is { } property:
                var owner = Resolve(target);
                return owner switch
                {
                    { Name: ImportedName.Namespace } => new ImportedName(owner.Module, property.Text),

                    // The default export of a CommonJS module is the module: import cp from 'child_process'; cp.exec(…).
                    { Name: ImportedName.Default } => new ImportedName(owner.Module, property.Text),
                    _ => null,
                };

            default:
                return null;
        }
    }

    /// <summary>
    /// The named nodes of the given kinds, in document order within each kind. The tree is walked once, however many
    /// rules ask (ADR 0079).
    /// </summary>
    public IEnumerable<TsNode> Nodes(params IReadOnlyList<string> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        if (nodesByKind is null)
        {
            nodesByKind = new Dictionary<string, List<TsNode>>(StringComparer.Ordinal) { [Root.Kind] = [Root] };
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

    /// <summary>The expression inside parentheses, <c>await</c>, <c>as</c>, <c>!</c> and type assertions.</summary>
    public static TsNode Unwrap(TsNode expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        while (true)
        {
            var inner = expression.Kind switch
            {
                "parenthesized_expression" or "non_null_expression" or "as_expression" or "satisfies_expression" or "await_expression"
                    => expression.NamedChildren.FirstOrDefault(),
                "type_assertion" => expression.NamedChildren.LastOrDefault(), // <T>value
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

    /// <summary>The string a string literal (or a template without substitutions) holds; null for anything else.</summary>
    public static string? StringValue(TsNode expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        expression = Unwrap(expression);
        return expression.Kind switch
        {
            "string" => string.Concat(expression.NamedChildren.Select(c => c.Kind == "escape_sequence" ? Unescape(c.Text) : c.Text)),
            "template_string" when !expression.NamedChildren.Any(c => c.Kind == "template_substitution") =>
                string.Concat(expression.NamedChildren.Select(c => c.Kind == "escape_sequence" ? Unescape(c.Text) : c.Text)),
            _ => null,
        };
    }

    /// <summary>The module of <c>require('x')</c> (or <c>import('x')</c>), without a <c>node:</c> prefix.</summary>
    private static string? RequiredModule(TsNode call)
    {
        if (call.Field("function") is not { Kind: "identifier" or "import", Text: "require" or "import" }
            || call.Field("arguments")?.NamedChildren.FirstOrDefault() is not { } argument
            || StringValue(argument) is not { } module)
        {
            return null;
        }

        return Normalize(module);
    }

    private void ReadImports(Dictionary<string, ImportedName> found)
    {
        foreach (var node in Root.Descendants())
        {
            switch (node.Kind)
            {
                // import cp = require('child_process') keeps its source in the require clause (TypeScript).
                case "import_statement" when (node.Field("source") ?? node.NamedChildren.FirstOrDefault(c => c.Kind == "import_require_clause")?.Field("source"))
                    is { } source && StringValue(source) is { } module:
                    ReadImportClause(node, Normalize(module), found);
                    break;

                // const cp = require('child_process'); const { exec, spawn: run } = require('child_process');
                case "variable_declarator" when node.Field("value") is { } value && RequiredModule(Unwrap(value)) is { } required:
                    BindPattern(node.Field("name"), new ImportedName(required, ImportedName.Namespace), found);
                    break;

                // const exec = require('child_process').exec;
                case "variable_declarator" when node.Field("value") is { Kind: "member_expression" } value
                    && node.Field("name") is { Kind: "identifier" } name && Resolve(value) is { } member:
                    found.TryAdd(name.Text, member);
                    break;
            }
        }
    }

    private static void ReadImportClause(TsNode statement, string module, Dictionary<string, ImportedName> found)
    {
        if (statement.NamedChildren.FirstOrDefault(c => c.Kind == "import_clause") is not { } clause)
        {
            // import cp = require('child_process') (TypeScript)
            if (statement.NamedChildren.FirstOrDefault(c => c.Kind == "import_require_clause")?.NamedChildren.FirstOrDefault() is { Kind: "identifier" } alias)
            {
                found.TryAdd(alias.Text, new ImportedName(module, ImportedName.Namespace));
            }

            return;
        }

        foreach (var part in clause.NamedChildren)
        {
            switch (part.Kind)
            {
                case "identifier":
                    found.TryAdd(part.Text, new ImportedName(module, ImportedName.Default));
                    break;

                case "namespace_import" when part.NamedChildren.LastOrDefault() is { Kind: "identifier" } name:
                    found.TryAdd(name.Text, new ImportedName(module, ImportedName.Namespace));
                    break;

                case "named_imports":
                    foreach (var specifier in part.NamedChildren.Where(s => s.Kind == "import_specifier"))
                    {
                        if (specifier.Field("name") is { } exported)
                        {
                            var local = specifier.Field("alias") ?? exported;
                            found.TryAdd(local.Text, new ImportedName(module, exported.Text));
                        }
                    }

                    break;
            }
        }
    }

    /// <summary>Binds the names of <c>x</c>, <c>{ a, b: c }</c> to the module or its members.</summary>
    private static void BindPattern(TsNode? pattern, ImportedName module, Dictionary<string, ImportedName> found)
    {
        switch (pattern?.Kind)
        {
            case "identifier":
                found.TryAdd(pattern.Text, module);
                break;

            case "object_pattern":
                foreach (var property in pattern.NamedChildren)
                {
                    switch (property.Kind)
                    {
                        case "shorthand_property_identifier_pattern":
                            found.TryAdd(property.Text, module with { Name = property.Text });
                            break;

                        case "pair_pattern" when property.Field("key") is { } key && property.Field("value") is { Kind: "identifier" } local:
                            found.TryAdd(local.Text, module with { Name = key.Text });
                            break;
                    }
                }

                break;
        }
    }

    private static string Normalize(string module) => module.StartsWith("node:", StringComparison.Ordinal) ? module[5..] : module;

    private static string Unescape(string escape) => escape switch
    {
        @"\n" => "\n",
        @"\t" => "\t",
        @"\r" => "\r",
        @"\0" => "\0",
        _ when escape.Length == 2 => escape[1..],
        _ => escape,
    };
}
