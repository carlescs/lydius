using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Types written as <c>any</c>: in annotations, assertions (<c>as any</c>, <c>&lt;any&gt;x</c>), type arguments,
/// type parameters, aliases and heritage clauses. <c>any</c> turns off type checking for every value it describes;
/// <c>unknown</c> or a specific type keeps it.
/// <para>
/// Syntactic: only <c>any</c> written in the code, not values that are <c>any</c> because their type comes from
/// untyped code. Ambient declarations (<c>declare …</c>, <c>declare module</c>, <c>declare global</c>), which describe
/// untyped JavaScript, are not reported, nor are rest parameters (<c>...args: any[]</c>) when the project sets
/// <c>ignoreRestArgs</c>. One finding per declaration, parameter or expression, however many <c>any</c>s it holds.
/// </para>
/// </summary>
[LydiusRule(
    RuleId,
    FindingKind.Sast,
    "No explicit any",
    Severity.Low,
    "Types written as any, which turn off type checking for the values they describe.",
    HelpUri = "https://typescript-eslint.io/rules/no-explicit-any/",
    Group = "Maintainability")]
[RuleParameter(
    IgnoreRestArgsParameter,
    RuleParameterType.Boolean,
    "Ignore rest parameters",
    "Leave any in rest parameters (...args: any[]) alone.",
    Default = false)]
public sealed class NoExplicitAnyRule(bool ignoreRestArgs = false) : ITypeScriptRule
{
    /// <summary>The rule id.</summary>
    public const string RuleId = "typescript/no-explicit-any";

    /// <summary>The parameter that leaves rest parameters alone.</summary>
    public const string IgnoreRestArgsParameter = "ignoreRestArgs";

    /// <summary>The smallest constructs that name where an <c>any</c> is: the finding is reported on them.</summary>
    private static readonly HashSet<string> OwnerKinds =
    [
        "required_parameter", "optional_parameter", "variable_declarator", "public_field_definition", "property_signature",
        "index_signature", "as_expression", "satisfies_expression", "type_assertion", "type_parameter",
        "type_alias_declaration", "call_expression", "new_expression", "implements_clause", "extends_clause",
        "extends_type_clause",
    ];

    /// <summary>Where the search for an owner stops: the <c>any</c> is then in a return type or a catch variable.</summary>
    private static readonly HashSet<string> BoundaryKinds =
    [
        "function_declaration", "generator_function_declaration", "function_expression", "function", "arrow_function",
        "method_definition", "method_signature", "abstract_method_signature", "function_signature", "call_signature",
        "construct_signature", "catch_clause", "statement_block", "class_body", "interface_body", "program",
    ];

    /// <summary>Takes <c>ignoreRestArgs</c> from the project's <see cref="RuleParameters"/>.</summary>
    public NoExplicitAnyRule(RuleParameters parameters)
        : this((parameters ?? throw new ArgumentNullException(nameof(parameters))).GetBoolean(IgnoreRestArgsParameter, false))
    {
    }

    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var owners = new HashSet<TsNode>();
        foreach (var node in tree.Root.Descendants("predefined_type"))
        {
            ct.ThrowIfCancellationRequested();
            if (node.Text != "any" || node.Ancestors().Any(a => a.Kind == "ambient_declaration"))
            {
                continue;
            }

            var owner = OwnerOf(node);
            if (ignoreRestArgs && IsRestParameter(owner))
            {
                continue;
            }

            if (owners.Add(owner))
            {
                yield return new TsRuleMatch(owner, $"Explicit 'any' in {Describe(owner)} turns off type checking: use 'unknown' or a specific type.");
            }
        }
    }

    private static TsNode OwnerOf(TsNode any)
    {
        var node = any;
        while (node.Parent is { } parent)
        {
            if (OwnerKinds.Contains(parent.Kind))
            {
                return parent;
            }

            if (BoundaryKinds.Contains(parent.Kind))
            {
                return node;
            }

            node = parent;
        }

        return node;
    }

    private static bool IsRestParameter(TsNode owner) =>
        owner.Kind == "required_parameter" && owner.Field("pattern")?.Kind == "rest_pattern";

    private static string Describe(TsNode owner) => owner.Kind switch
    {
        "required_parameter" or "optional_parameter" => $"parameter '{ParameterName(owner)}'",
        "variable_declarator" => $"variable '{owner.Field("name")?.Text}'",
        "public_field_definition" => $"field '{owner.Field("name")?.Text}'",
        "property_signature" => $"property '{owner.Field("name")?.Text}'",
        "index_signature" => "an index signature",
        "as_expression" or "satisfies_expression" or "type_assertion" => "a type assertion",
        "type_parameter" => $"type parameter '{owner.Field("name")?.Text}'",
        "type_alias_declaration" => $"type '{owner.Field("name")?.Text}'",
        "call_expression" or "new_expression" => "a type argument",
        "implements_clause" or "extends_clause" or "extends_type_clause" => "a heritage clause",
        "type_annotation" when owner.Parent?.Kind == "catch_clause" => "a catch clause variable",
        "type_annotation" => "a return type",
        _ => "a type",
    };

    private static string? ParameterName(TsNode parameter)
    {
        var pattern = parameter.Field("pattern");
        return pattern?.Kind == "rest_pattern" ? pattern.NamedChildren.FirstOrDefault()?.Text : pattern?.Text;
    }
}
