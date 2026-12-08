using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>let</c> and <c>var</c> declarations that are initialized when declared (or bound by <c>for…of</c>/<c>for…in</c>)
/// and never reassigned. Declaring them with <c>const</c> makes the binding's immutability explicit.
/// <para>
/// Declarations without an initializer (<c>let x;</c>), ambient declarations (<c>declare let</c>, <c>declare var</c>,
/// <c>declare global</c>), multi-declarator or destructuring statements where any binding is reassigned or
/// uninitialized, single-statement <c>var</c> bodies (<c>if (c) var x = 1;</c>), and <c>var</c> bindings that are
/// redeclared, read before their declaration, or referenced outside their enclosing block are not reported.
/// </para>
/// </summary>
[LydiusRule(
    "typescript/prefer-const",
    FindingKind.Sast,
    "Prefer const",
    Severity.Low,
    "var or let declarations that are never reassigned and could be const.",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Web/JavaScript/Reference/Statements/const")]
public sealed class PreferConstRule : ITypeScriptRule
{
    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Root.Descendants())
        {
            ct.ThrowIfCancellationRequested();
            var match = node.Kind switch
            {
                "lexical_declaration" when node.Field("kind")?.Text == "let" => AnalyzeDeclaration(node, "let", isVar: false),
                "variable_declaration" => AnalyzeDeclaration(node, "var", isVar: true),
                "for_in_statement" when node.Field("kind")?.Text is { } kind and ("let" or "var") => AnalyzeForIn(node, kind, isVar: kind == "var"),
                _ => null,
            };
            if (match is not null)
            {
                yield return match;
            }
        }
    }

    private static TsRuleMatch? AnalyzeDeclaration(TsNode declaration, string keyword, bool isVar)
    {
        if (declaration.IsError || IsAmbient(declaration) || isVar && !CanUseConstInParent(declaration))
        {
            return null;
        }

        if (!TryCollectInitializedDeclarators(declaration, out var declarators, out var names))
        {
            return null;
        }

        var immediateScope = FindLexicalScope(declaration);
        var scope = isVar ? FindVarScope(declaration) : immediateScope;
        if (scope is null || immediateScope is null)
        {
            return null;
        }

        var nameSet = new HashSet<string>(names, StringComparer.Ordinal);
        if (HasReassignmentOrHazard(scope, declaration, immediateScope, isVar, nameSet))
        {
            return null;
        }

        var target = declarators.Count == 1 ? declarators[0].Field("name")! : declaration;
        return new TsRuleMatch(target, FormatMessage(names, keyword));
    }

    private static bool TryCollectInitializedDeclarators(TsNode declaration, out List<TsNode> declarators, out List<string> names)
    {
        declarators = [];
        names = [];
        foreach (var child in declaration.NamedChildren)
        {
            if (child.Kind != "variable_declarator")
            {
                continue;
            }

            if (!HasValidInitializer(child))
            {
                return false;
            }

            declarators.Add(child);
            CollectBoundNames(child.Field("name")!, names);
        }

        return declarators.Count > 0 && names.Count > 0;
    }

    private static bool HasValidInitializer(TsNode declarator) =>
        !declarator.IsError
        && declarator.Field("value") is not null
        && declarator.Field("name") is { IsError: false };

    private static TsRuleMatch? AnalyzeForIn(TsNode statement, string keyword, bool isVar)
    {
        if (statement.IsError || IsAmbient(statement) || statement.Field("left") is not { } left || left.IsError)
        {
            return null;
        }

        var names = new List<string>();
        CollectBoundNames(left, names);
        if (names.Count == 0)
        {
            return null;
        }

        var scope = isVar ? FindVarScope(statement) : statement;
        if (scope is null)
        {
            return null;
        }

        var nameSet = new HashSet<string>(names, StringComparer.Ordinal);
        if (HasReassignmentOrHazard(scope, statement, statement, isVar, nameSet))
        {
            return null;
        }

        return new TsRuleMatch(left, FormatMessage(names, keyword));
    }

    private static bool HasReassignmentOrHazard(TsNode scope, TsNode declaration, TsNode immediateScope, bool isVar, HashSet<string> names)
    {
        if (isVar && HasEnclosingParameterConflict(declaration, scope, names))
        {
            return true;
        }

        var state = new WalkState(declaration, immediateScope, isVar);
        return Walk(scope, names, state, insideImmediateScope: scope.Equals(immediateScope), insideNestedFunction: false);
    }

    private static bool Walk(TsNode node, HashSet<string> activeNames, WalkState state, bool insideImmediateScope, bool insideNestedFunction)
    {
        if (activeNames.Count == 0 || IsTypeOnlyNode(node))
        {
            return false;
        }

        var nowInsideImmediate = insideImmediateScope || node.Equals(state.ImmediateScope);
        if (node.Equals(state.Declaration))
        {
            var result = WalkDeclarationInitializers(node, activeNames, state, nowInsideImmediate, insideNestedFunction);
            state.PassedDeclaration = true;
            return result;
        }

        if (!node.Equals(state.Scope) && TryWalkShadowedScope(node, activeNames, state, nowInsideImmediate, insideNestedFunction, out var shadowedResult))
        {
            return shadowedResult;
        }

        if (HasVarHazardAtNode(node, activeNames, state, nowInsideImmediate, insideNestedFunction))
        {
            return true;
        }

        return IsReassignment(node, activeNames)
            || WalkChildren(node, activeNames, state, nowInsideImmediate, insideNestedFunction);
    }

    private static bool TryWalkShadowedScope(
        TsNode node, HashSet<string> activeNames, WalkState state, bool insideImmediateScope, bool insideNestedFunction, out bool result)
    {
        if (IsFunctionScope(node))
        {
            result = WalkNestedFunction(node, activeNames, state, insideImmediateScope, insideNestedFunction);
            return true;
        }

        switch (node.Kind)
        {
            case "for_in_statement":
                result = WalkForIn(node, activeNames, state, insideImmediateScope, insideNestedFunction);
                return true;
            case "for_statement" when node.Field("initializer") is { Kind: "lexical_declaration" } init:
                result = WalkWithExcludedNames(node, CollectDeclarationNameSet(init), activeNames, state, insideImmediateScope, insideNestedFunction);
                return true;
            case "catch_clause":
                result = WalkWithExcludedNames(node, CollectCatchParameterNames(node), activeNames, state, insideImmediateScope, insideNestedFunction);
                return true;
            case "statement_block" or "switch_body" when !node.Equals(state.Scope.Field("body")):
                result = WalkWithExcludedNames(node, CollectLexicalDeclarations(node), activeNames, state, insideImmediateScope, insideNestedFunction);
                return true;
            default:
                result = false;
                return false;
        }
    }

    private static bool WalkNestedFunction(
        TsNode function, HashSet<string> activeNames, WalkState state, bool insideImmediateScope, bool insideNestedFunction)
    {
        if (IsVarFunctionRedeclaration(function, activeNames, state, insideNestedFunction))
        {
            return true;
        }

        var remaining = Subtract(activeNames, CollectFunctionLocals(function));
        return remaining.Count > 0 && WalkChildren(function, remaining, state, insideImmediateScope, insideNestedFunction: true);
    }

    private static bool WalkWithExcludedNames(
        TsNode node, HashSet<string> shadowed, HashSet<string> activeNames, WalkState state, bool insideImmediateScope, bool insideNestedFunction)
    {
        var remaining = Subtract(activeNames, shadowed);
        return remaining.Count > 0 && WalkChildren(node, remaining, state, insideImmediateScope, insideNestedFunction);
    }

    private static bool HasVarHazardAtNode(
        TsNode node, HashSet<string> activeNames, WalkState state, bool insideImmediateScope, bool insideNestedFunction)
    {
        if (!state.IsVar)
        {
            return false;
        }

        if (HasVarRedeclarationAtNode(node, activeNames, insideNestedFunction))
        {
            return true;
        }

        var outsideImmediateOrBeforeDeclaration = !insideImmediateScope || !state.PassedDeclaration && !insideNestedFunction;
        return outsideImmediateOrBeforeDeclaration && IsVariableRead(node, activeNames);
    }

    private static bool HasVarRedeclarationAtNode(TsNode node, HashSet<string> activeNames, bool insideNestedFunction)
    {
        if (insideNestedFunction)
        {
            return false;
        }

        return node.Kind == "variable_declaration"
            ? CollectDeclarationNameSet(node).Overlaps(activeNames)
            : IsFunctionDeclarationNamed(node, activeNames);
    }

    private static bool IsVarFunctionRedeclaration(TsNode node, HashSet<string> activeNames, WalkState state, bool insideNestedFunction) =>
        state.IsVar && !insideNestedFunction && IsFunctionDeclarationNamed(node, activeNames);

    private static bool IsFunctionDeclarationNamed(TsNode node, HashSet<string> activeNames) =>
        node.Kind is "function_declaration" or "generator_function_declaration"
        && node.Field("name") is { } fnName
        && activeNames.Contains(fnName.Text);

    private static HashSet<string> CollectCatchParameterNames(TsNode catchClause)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        if (catchClause.Field("parameter") is { } param)
        {
            CollectBoundNames(param, names);
        }

        return names;
    }

    private static HashSet<string> CollectDeclarationNameSet(TsNode declaration)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        CollectDeclarationNames(declaration, names);
        return names;
    }

    private static bool WalkDeclarationInitializers(TsNode declaration, HashSet<string> activeNames, WalkState state, bool insideImmediateScope, bool insideNestedFunction)
    {
        if (declaration.Kind == "for_in_statement")
        {
            if (declaration.Field("right") is { } right && Walk(right, activeNames, state, insideImmediateScope, insideNestedFunction))
            {
                return true;
            }

            state.PassedDeclaration = true;
            return declaration.Field("body") is { } body && Walk(body, activeNames, state, insideImmediateScope, insideNestedFunction);
        }

        foreach (var declarator in declaration.NamedChildren.Where(c => c.Kind == "variable_declarator"))
        {
            if (declarator.Field("value") is { } value && Walk(value, activeNames, state, insideImmediateScope, insideNestedFunction))
            {
                return true;
            }
        }

        return false;
    }

    private static bool WalkForIn(TsNode forIn, HashSet<string> activeNames, WalkState state, bool insideImmediateScope, bool insideNestedFunction)
    {
        if (forIn.Field("right") is { } right && Walk(right, activeNames, state, insideImmediateScope, insideNestedFunction))
        {
            return true;
        }

        var kind = forIn.Field("kind")?.Text;
        var left = forIn.Field("left");

        if (kind is "let" or "const")
        {
            return WalkLexicalForInBody(forIn, left, activeNames, state, insideImmediateScope, insideNestedFunction);
        }

        if (HasUnqualifiedForInWriteOrRedeclaration(kind, left, activeNames, state, insideNestedFunction))
        {
            return true;
        }

        return left is not null && Walk(left, activeNames, state, insideImmediateScope, insideNestedFunction)
            || forIn.Field("body") is { } forBody && Walk(forBody, activeNames, state, insideImmediateScope, insideNestedFunction);
    }

    private static bool WalkLexicalForInBody(
        TsNode forIn, TsNode? left, HashSet<string> activeNames, WalkState state, bool insideImmediateScope, bool insideNestedFunction)
    {
        var shadowed = new HashSet<string>(StringComparer.Ordinal);
        if (left is not null)
        {
            CollectBoundNames(left, shadowed);
        }

        var remaining = Subtract(activeNames, shadowed);
        return remaining.Count > 0
            && forIn.Field("body") is { } body
            && Walk(body, remaining, state, insideImmediateScope, insideNestedFunction);
    }

    private static bool HasUnqualifiedForInWriteOrRedeclaration(
        string? kind, TsNode? left, HashSet<string> activeNames, WalkState state, bool insideNestedFunction)
    {
        if (left is null)
        {
            return false;
        }

        if (kind is null && WritesTo(left, activeNames))
        {
            return true;
        }

        if (kind != "var" || !state.IsVar || insideNestedFunction)
        {
            return false;
        }

        var redeclared = new HashSet<string>(StringComparer.Ordinal);
        CollectBoundNames(left, redeclared);
        return redeclared.Overlaps(activeNames);
    }

    private static bool WalkChildren(TsNode node, HashSet<string> activeNames, WalkState state, bool insideImmediateScope, bool insideNestedFunction)
    {
        foreach (var child in node.NamedChildren)
        {
            if (Walk(child, activeNames, state, insideImmediateScope, insideNestedFunction))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsReassignment(TsNode node, HashSet<string> activeNames) => node.Kind switch
    {
        "assignment_expression" => node.Field("left") is { } left && WritesTo(left, activeNames),
        "augmented_assignment_expression" => node.Field("left") is { } left && TsSyntaxTree.Unwrap(left) is { Kind: "identifier" } target && activeNames.Contains(target.Text),
        "update_expression" => node.Field("argument") is { } arg && TsSyntaxTree.Unwrap(arg) is { Kind: "identifier" } target && activeNames.Contains(target.Text),
        _ => false,
    };

    private static bool WritesTo(TsNode target, HashSet<string> activeNames)
    {
        target = TsSyntaxTree.Unwrap(target);
        return target.Kind switch
        {
            "identifier" or "shorthand_property_identifier_pattern" => activeNames.Contains(target.Text),
            "array_pattern" or "object_pattern" or "rest_pattern" => target.NamedChildren.Any(c => WritesTo(c, activeNames)),
            "assignment_pattern" or "object_assignment_pattern" => target.Field("left") is { } left && WritesTo(left, activeNames),
            "pair_pattern" => target.Field("value") is { } value && WritesTo(value, activeNames),
            _ => false,
        };
    }

    private static bool IsVariableRead(TsNode node, HashSet<string> activeNames)
    {
        if (node.Kind == "shorthand_property_identifier")
        {
            return activeNames.Contains(node.Text);
        }

        if (node.Kind != "identifier" || !activeNames.Contains(node.Text))
        {
            return false;
        }

        return node.Parent is not { } parent || IsNonBindingIdentifierRead(node, parent);
    }

    private static bool IsNonBindingIdentifierRead(TsNode node, TsNode parent) => parent.Kind switch
    {
        "import_specifier" => IsImportLocalBinding(node, parent),
        "export_specifier" => node.Equals(parent.Field("name")),
        "variable_declarator" => !node.Equals(parent.Field("name")),
        "required_parameter" or "optional_parameter" => !node.Equals(parent.Field("pattern")),
        _ when IsNamedDeclarationParent(parent.Kind) => !node.Equals(parent.Field("name")),
        _ => true,
    };

    private static bool IsImportLocalBinding(TsNode node, TsNode importSpecifier) =>
        node.Equals(importSpecifier.Field("alias"))
        || importSpecifier.Field("alias") is null && node.Equals(importSpecifier.Field("name"));

    private static bool IsNamedDeclarationParent(string kind) => kind is
        "function_declaration" or "generator_function_declaration" or "function_expression"
        or "generator_function" or "method_definition" or "class_declaration" or "abstract_class_declaration";

    private static bool HasEnclosingParameterConflict(TsNode declaration, TsNode varScope, HashSet<string> names)
    {
        var parameters = new HashSet<string>(StringComparer.Ordinal);
        CollectParameters(varScope, parameters);
        if (parameters.Overlaps(names))
        {
            return true;
        }

        foreach (var ancestor in declaration.Ancestors())
        {
            if (ancestor.Equals(varScope))
            {
                break;
            }

            if (ancestor.Kind == "catch_clause" && CollectCatchParameterNames(ancestor).Overlaps(names))
            {
                return true;
            }
        }

        return false;
    }

    private static HashSet<string> CollectFunctionLocals(TsNode function)
    {
        var locals = new HashSet<string>(StringComparer.Ordinal);
        CollectParameters(function, locals);
        if (function.Kind is "function_expression" or "generator_function" && function.Field("name") is { } fnName)
        {
            locals.Add(fnName.Text);
        }

        if (function.Field("body") is { } body)
        {
            CollectHoistedAndLexicalLocals(body, locals);
        }
        else if (function.Kind is "class_static_block" or "internal_module")
        {
            CollectHoistedAndLexicalLocals(function, locals);
        }

        return locals;
    }

    private static void CollectHoistedAndLexicalLocals(TsNode node, HashSet<string> locals)
    {
        var inSwitch = node.Kind == "switch_body";
        foreach (var child in node.NamedChildren)
        {
            CollectChildLocals(child, inSwitch, locals);
        }
    }

    private static void CollectChildLocals(TsNode child, bool inSwitch, HashSet<string> locals)
    {
        switch (child.Kind)
        {
            case "lexical_declaration" or "variable_declaration":
                CollectDeclarationNames(child, locals);
                break;
            case "for_in_statement":
                CollectForInLocals(child, locals);
                break;
            case "for_statement":
                CollectForLocals(child, locals);
                break;
            case "export_statement":
                CollectHoistedAndLexicalLocals(child, locals);
                break;
            case "switch_case" or "switch_default" when inSwitch:
                CollectHoistedAndLexicalLocals(child, locals);
                break;
            case "function_declaration" or "generator_function_declaration" or "class_declaration" or "abstract_class_declaration":
                AddNamedNode(child, locals);
                break;
            default:
                if (!IsFunctionScope(child) && !IsTypeOnlyNode(child))
                {
                    CollectHoistedVars(child, locals);
                }

                break;
        }
    }

    private static void CollectForInLocals(TsNode forIn, HashSet<string> locals)
    {
        if (forIn.Field("kind")?.Text is "let" or "var" && forIn.Field("left") is { } left)
        {
            CollectBoundNames(left, locals);
        }

        if (forIn.Field("body") is { } body)
        {
            CollectHoistedVars(body, locals);
        }
    }

    private static void CollectForLocals(TsNode forStmt, HashSet<string> locals)
    {
        if (forStmt.Field("initializer") is { Kind: "lexical_declaration" or "variable_declaration" } init)
        {
            CollectDeclarationNames(init, locals);
        }

        if (forStmt.Field("body") is { } body)
        {
            CollectHoistedVars(body, locals);
        }
    }

    private static void AddNamedNode(TsNode node, HashSet<string> names)
    {
        if (node.Field("name") is { } name)
        {
            names.Add(name.Text);
        }
    }

    private static void CollectHoistedVars(TsNode node, HashSet<string> locals)
    {
        foreach (var child in node.NamedChildren)
        {
            if (IsFunctionScope(child) || IsTypeOnlyNode(child))
            {
                continue;
            }

            switch (child.Kind)
            {
                case "variable_declaration":
                    CollectDeclarationNames(child, locals);
                    break;
                case "for_in_statement" when child.Field("kind")?.Text == "var":
                    if (child.Field("left") is { } left)
                    {
                        CollectBoundNames(left, locals);
                    }

                    if (child.Field("body") is { } forInBody)
                    {
                        CollectHoistedVars(forInBody, locals);
                    }

                    break;
                case "function_declaration" or "generator_function_declaration":
                    if (child.Field("name") is { } name)
                    {
                        locals.Add(name.Text);
                    }

                    break;
                default:
                    CollectHoistedVars(child, locals);
                    break;
            }
        }
    }

    private static HashSet<string> CollectLexicalDeclarations(TsNode block)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var child in block.NamedChildren)
        {
            switch (child.Kind)
            {
                case "lexical_declaration":
                    CollectDeclarationNames(child, names);
                    break;
                case "function_declaration" or "generator_function_declaration" or "class_declaration" or "abstract_class_declaration":
                    if (child.Field("name") is { } name)
                    {
                        names.Add(name.Text);
                    }

                    break;
                case "export_statement":
                    CollectLexicalFromExport(child, names);
                    break;
                case "switch_case" or "switch_default" when block.Kind == "switch_body":
                    foreach (var inner in CollectLexicalDeclarations(child))
                    {
                        names.Add(inner);
                    }

                    break;
            }
        }

        return names;
    }

    private static void CollectLexicalFromExport(TsNode exportNode, HashSet<string> names)
    {
        foreach (var child in exportNode.NamedChildren)
        {
            switch (child.Kind)
            {
                case "lexical_declaration":
                    CollectDeclarationNames(child, names);
                    break;
                case "function_declaration" or "generator_function_declaration" or "class_declaration" or "abstract_class_declaration":
                    if (child.Field("name") is { } name)
                    {
                        names.Add(name.Text);
                    }

                    break;
            }
        }
    }

    private static void CollectParameters(TsNode function, HashSet<string> names)
    {
        if (function.Field("parameter") is { } single)
        {
            CollectBoundNames(single, names);
        }

        if (function.Field("parameters") is not { } parameters)
        {
            return;
        }

        foreach (var param in parameters.NamedChildren)
        {
            switch (param.Kind)
            {
                case "required_parameter" or "optional_parameter":
                    if (param.Field("pattern") is { } pattern)
                    {
                        CollectBoundNames(pattern, names);
                    }
                    else
                    {
                        foreach (var child in param.NamedChildren)
                        {
                            if (child.Kind is "identifier" or "object_pattern" or "array_pattern" or "rest_pattern")
                            {
                                CollectBoundNames(child, names);
                                break;
                            }
                        }
                    }

                    break;
                default:
                    CollectBoundNames(param, names);
                    break;
            }
        }
    }

    private static void CollectDeclarationNames(TsNode declaration, ICollection<string> names)
    {
        foreach (var declarator in declaration.NamedChildren.Where(c => c.Kind == "variable_declarator"))
        {
            if (declarator.Field("name") is { } nameNode)
            {
                CollectBoundNames(nameNode, names);
            }
        }
    }

    private static void CollectBoundNames(TsNode pattern, ICollection<string> names)
    {
        switch (pattern.Kind)
        {
            case "identifier" or "shorthand_property_identifier_pattern":
                names.Add(pattern.Text);
                break;
            case "array_pattern" or "object_pattern" or "rest_pattern":
                foreach (var child in pattern.NamedChildren)
                {
                    CollectBoundNames(child, names);
                }

                break;
            case "assignment_pattern" or "object_assignment_pattern":
                if (pattern.Field("left") is { } left)
                {
                    CollectBoundNames(left, names);
                }

                break;
            case "pair_pattern":
                if (pattern.Field("value") is { } value)
                {
                    CollectBoundNames(value, names);
                }

                break;
        }
    }

    private static bool IsAmbient(TsNode node) => node.Ancestors().Any(a => a.Kind == "ambient_declaration");

    private static bool CanUseConstInParent(TsNode declaration) => declaration.Parent is { } parent && parent.Kind switch
    {
        "program" or "statement_block" or "switch_case" or "switch_default" or "export_statement" or "class_static_block" => true,
        "for_statement" => declaration.Equals(parent.Field("initializer")),
        _ => false,
    };

    private static TsNode? FindLexicalScope(TsNode declaration)
    {
        if (declaration.Parent is { Kind: "for_statement" } forStmt && declaration.Equals(forStmt.Field("initializer")))
        {
            return forStmt;
        }

        return declaration.Ancestors().FirstOrDefault(a => a.Kind is "statement_block" or "switch_body" or "program" or "class_static_block" or "internal_module");
    }

    private static TsNode? FindVarScope(TsNode node) => node.Ancestors().FirstOrDefault(IsFunctionScope);

    private static bool IsFunctionScope(TsNode node) => node.Kind is "program" or "function_declaration" or "function_expression"
        or "function" or "arrow_function" or "generator_function_declaration" or "generator_function"
        or "method_definition" or "class_static_block" or "internal_module";

    private static bool IsTypeOnlyNode(TsNode node) => node.Kind is "type_annotation" or "type_arguments" or "type_parameters"
        or "type_alias_declaration" or "interface_declaration" or "implements_clause" or "extends_type_clause" or "type_query";

    private static HashSet<string> Subtract(HashSet<string> source, HashSet<string> excluded)
    {
        if (excluded.Count == 0)
        {
            return source;
        }

        var result = new HashSet<string>(source, StringComparer.Ordinal);
        result.ExceptWith(excluded);
        return result;
    }

    private static string FormatMessage(List<string> names, string keyword) => names.Count == 1
        ? $"'{names[0]}' is declared with '{keyword}' and never reassigned. Use 'const' instead."
        : $"Variables {string.Join(", ", names.Select(n => $"'{n}'"))} are declared with '{keyword}' and never reassigned. Use 'const' instead.";

    private sealed class WalkState(TsNode declaration, TsNode immediateScope, bool isVar)
    {
        public TsNode Declaration { get; } = declaration;
        public TsNode ImmediateScope { get; } = immediateScope;
        public TsNode Scope { get; } = isVar ? FindVarScope(declaration)! : immediateScope;
        public bool IsVar { get; } = isVar;
        public bool PassedDeclaration { get; set; }
    }
}
