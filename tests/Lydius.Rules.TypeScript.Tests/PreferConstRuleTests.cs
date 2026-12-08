using Lydius.Analyzers.TypeScript;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;

namespace Lydius.Rules.TypeScript.Tests;

public sealed class PreferConstRuleTests
{
    private const string RuleId = "typescript/prefer-const";

    [Fact]
    public void Reports_let_with_low_severity_line_and_help_link()
    {
        const string Code = """
            function greet(name: string) {
              let message = `Hello, ${name}`;
              return message;
            }
            """;

        var finding = Assert.Single(Analyze(Code), f => f.RuleId == RuleId);

        Assert.Equal(Severity.Low, finding.Severity);
        Assert.Equal(2, finding.Location.StartLine);
        Assert.Equal(2, finding.Location.EndLine);
        Assert.Equal(new Uri("https://developer.mozilla.org/en-US/docs/Web/JavaScript/Reference/Statements/const"), finding.HelpUri);
        Assert.Contains("'message'", finding.Message, StringComparison.Ordinal);
        Assert.Contains("'let'", finding.Message, StringComparison.Ordinal);
        Assert.Contains("'const'", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Reports_var_and_mentions_var_in_message()
    {
        const string Code = """
            function compute() {
              var factor = 3;
              return factor * 2;
            }
            """;

        var finding = Assert.Single(Analyze(Code), f => f.RuleId == RuleId);

        Assert.Equal(Severity.Low, finding.Severity);
        Assert.Equal(2, finding.Location.StartLine);
        Assert.Contains("'factor'", finding.Message, StringComparison.Ordinal);
        Assert.Contains("'var'", finding.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("let x = 1; x = 2;")]
    [InlineData("let x = 1; (x) = 2;")]
    [InlineData("let x = 1; x += 2;")]
    [InlineData("let x: number | null = null; x ??= 1;")]
    [InlineData("let x = true; x &&= false;")]
    [InlineData("let x = 0; x++;")]
    [InlineData("let x = 0; --x;")]
    [InlineData("let x = 1; [x] = [2];")]
    [InlineData("let x = 1; ({ x } = { x: 2 });")]
    [InlineData("let x = 1; ({ a: x = 0 } = { a: 2 });")]
    [InlineData("let x = 1; ([x] = [2]);")]
    [InlineData("let x = 0; for (x of [1, 2]) { console.log(x); }")]
    [InlineData("let x = ''; for (x in { a: 1 }) { console.log(x); }")]
    [InlineData("let x = 1; function inner() { x = 2; } inner();")]
    [InlineData("let x = 1; const arrow = () => { x += 1; }; arrow();")]
    [InlineData("let x = () => { x = () => {}; };")]
    public void Ignores_variables_reassigned_in_any_form(string code)
    {
        Assert.DoesNotContain(Analyze(code), f => f.RuleId == RuleId);
    }

    [Theory]
    [InlineData("let obj = { a: 1 }; obj.a = 2;")]
    [InlineData("let arr = [1, 2]; arr.push(3); arr[0] = 9;")]
    [InlineData("let x = 1; const obj = { x }; return obj;")]
    [InlineData("let x = 1; const obj = { x: 2 }; obj.x = 3; return x;")]
    [InlineData("let x = 1; type T = typeof x; const y: T = x;")]
    [InlineData("let x = 1; let obj = { [x]: 'a' }; obj[x] = 'b';")]
    public void Reports_when_only_properties_or_unrelated_names_change(string code)
    {
        Assert.Contains(Analyze(code), f => f.RuleId == RuleId);
    }

    [Fact]
    public void Handles_nested_destructuring_renaming_defaults_and_rest()
    {
        const string Positive = """
            function f(input: any) {
              let { a: renamed, b = 1, nested: [first, ...rest] } = input;
              rest.push(first);
              return renamed + b + rest.length;
            }
            """;
        const string ReassignedRenamed = """
            function f(input: any) {
              let { a: renamed } = input;
              renamed = 2;
              return renamed;
            }
            """;
        const string ReassignedRest = """
            function f(input: any) {
              let { a, ...rest } = input;
              rest = {};
              return a;
            }
            """;
        const string ReassignedDefaultSideEffect = """
            let fallback = 1;
            function f(input: any) {
              let { a = (fallback = 2) } = input;
              return a + fallback;
            }
            """;

        var positiveFinding = Assert.Single(Analyze(Positive), f => f.RuleId == RuleId);
        Assert.Contains("'renamed'", positiveFinding.Message, StringComparison.Ordinal);
        Assert.Contains("'b'", positiveFinding.Message, StringComparison.Ordinal);
        Assert.Contains("'first'", positiveFinding.Message, StringComparison.Ordinal);
        Assert.Contains("'rest'", positiveFinding.Message, StringComparison.Ordinal);

        Assert.DoesNotContain(Analyze(ReassignedRenamed), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(ReassignedRest), f => f.RuleId == RuleId);

        // 'let { a = ... }' is never reassigned, while 'fallback' is reassigned in the default expression.
        var defaultFinding = Assert.Single(Analyze(ReassignedDefaultSideEffect), f => f.RuleId == RuleId);
        Assert.Contains("'a'", defaultFinding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Respects_multi_declarator_statements()
    {
        const string AllConst = "let a = 1, b = 2; return a + b;";
        const string OneReassigned = "let a = 1, b = 2; b = 3; return a + b;";
        const string OneUninitialized = "let a = 1, b; b = 2; return a + b;";
        const string ForHeaderWithLength = "for (let i = 0, len = arr.length; i < len; i++) { console.log(i); }";

        var finding = Assert.Single(Analyze(AllConst), f => f.RuleId == RuleId);
        Assert.Contains("'a'", finding.Message, StringComparison.Ordinal);
        Assert.Contains("'b'", finding.Message, StringComparison.Ordinal);

        Assert.DoesNotContain(Analyze(OneReassigned), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(OneUninitialized), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(ForHeaderWithLength), f => f.RuleId == RuleId);
    }

    [Fact]
    public void Respects_shadowing_in_blocks_functions_catch_and_loops()
    {
        const string Code = """
            let x = 1;
            {
              let x = 2;
              x = 3;
            }
            function withParam(x: number) {
              x = 4;
            }
            function withDestructuredParam({ x }: { x: number }) {
              x = 5;
            }
            const arrow = (x: number) => {
              x = 6;
            };
            try {
              throw new Error();
            } catch (x) {
              x = null;
            }
            for (let x of [1, 2]) {
              x = 7;
            }
            for (let x = 0; x < 2; x++) {
              console.log(x);
            }
            console.log(x);
            """;

        var finding = Assert.Single(Analyze(Code), f => f.RuleId == RuleId);
        Assert.Equal(1, finding.Location.StartLine);
    }

    [Fact]
    public void Respects_switch_body_lexical_scope()
    {
        const string SharedSwitchScope = """
            function f(v: number) {
              switch (v) {
                case 1:
                  let x = 1;
                  break;
                case 2:
                  x = 2;
                  break;
              }
            }
            """;
        const string BlockInsideCase = """
            function f(v: number) {
              switch (v) {
                case 1: {
                  let x = 1;
                  console.log(x);
                  break;
                }
              }
            }
            """;

        Assert.DoesNotContain(Analyze(SharedSwitchScope), f => f.RuleId == RuleId);
        Assert.Single(Analyze(BlockInsideCase), f => f.RuleId == RuleId);
    }

    [Fact]
    public void Handles_var_hoisting_redeclarations_tdz_and_single_statement_contexts()
    {
        const string ReadOutsideBlock = "function f(c: boolean) { if (c) { var x = 1; } return x; }";
        const string ReadBeforeDeclaration = "function f() { console.log(x); var x = 1; }";
        const string SelfReferentialVar = "function f() { var x = x || 1; return x; }";
        const string RedeclaredVar = "function f(c: boolean) { if (c) { var x = 1; } else { var x = 2; } return x; }";
        const string VarConflictsWithFunction = "function f() { var x = 1; function x() {} return x; }";
        const string VarConflictsWithParam = "function f(x: number) { var x = 1; return x; }";
        const string VarConflictsWithCatch = "function f() { try {} catch (x) { var x = 1; } }";
        const string SingleStatementIf = "function f(c: boolean) { if (c) var x = 1; }";
        const string SingleStatementWhile = "function f(c: boolean) { while (c) var x = 1; }";
        const string VarForOfReadAfterLoop = "function f(items: string[]) { for (var x of items) {} return x; }";
        const string VarUsedInNestedFunctionAfter = "function f() { const g = () => x; var x = 1; return g(); }";
        const string VarForOfInsideLoopOnly = "function f(items: string[]) { for (var x of items) { console.log(x); } }";
        const string VarInBlockOnly = "function f(c: boolean) { if (c) { var x = 1; console.log(x); } }";

        Assert.DoesNotContain(Analyze(ReadOutsideBlock), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(ReadBeforeDeclaration), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(SelfReferentialVar), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(RedeclaredVar), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(VarConflictsWithFunction), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(VarConflictsWithParam), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(VarConflictsWithCatch), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(SingleStatementIf), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(SingleStatementWhile), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(VarForOfReadAfterLoop), f => f.RuleId == RuleId);

        Assert.Single(Analyze(VarUsedInNestedFunctionAfter), f => f.RuleId == RuleId);
        Assert.Single(Analyze(VarForOfInsideLoopOnly), f => f.RuleId == RuleId);
        Assert.Single(Analyze(VarInBlockOnly), f => f.RuleId == RuleId);
    }

    [Fact]
    public void Ignores_ambient_and_uninitialized_declarations_and_using()
    {
        const string Code = """
            declare let a: number;
            declare var b: string;
            declare global {
              var g: number;
            }
            declare namespace N {
              let m: boolean;
            }
            let uninitialized: number;
            var alsoUninitialized;
            """;

        Assert.DoesNotContain(Analyze(Code), f => f.RuleId == RuleId);
    }

    [Fact]
    public void Analyzes_javascript_and_tsx_dialects()
    {
        var jsFindings = Analyze("var name = 'world';\nfor (let ch of name) { console.log(ch); }", TsDialect.JavaScript);
        var tsxFindings = Analyze("export function App() { let title = 'Lydius'; return <h1>{title}</h1>; }", TsDialect.Tsx);

        Assert.Equal(2, jsFindings.Count(f => f.RuleId == RuleId));
        Assert.Single(tsxFindings, f => f.RuleId == RuleId);
    }

    [Fact]
    public void Keeps_fingerprint_when_initializer_body_or_surrounding_lines_change()
    {
        const string First = """
            function outer() {
              let handler = () => {
                return 1;
              };
              return handler;
            }
            """;
        const string Edited = """
            function outer() {
              // comment shifts lines
              let handler = () => {
                const value = 42;
                return value;
              };
              return handler;
            }
            """;

        var firstFinding = Assert.Single(Analyze(First), f => f.RuleId == RuleId);
        var editedFinding = Assert.Single(Analyze(Edited), f => f.RuleId == RuleId);

        Assert.NotEqual(firstFinding.Location.StartLine, editedFinding.Location.StartLine);
        Assert.Equal(firstFinding.Fingerprint, editedFinding.Fingerprint);
    }

    [Fact]
    public async Task Allows_declaration_when_suppressed_with_lydius_allow()
    {
        var root = Directory.CreateTempSubdirectory("lydius-prefer-const-").FullName;
        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(root, "app.ts"),
                """
                export function run() {
                  // lydius:allow intentional let for future mutation
                  let count = 1;
                  let active = true; // lydius:allow
                  return active ? count : 0;
                }
                """,
                TestContext.Current.CancellationToken);

            var result = await new TypeScriptAnalyzer(TestRules.All).ScanAsync(
                new Workspace(root), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

            Assert.DoesNotContain(result.Findings, f => f.RuleId == RuleId);
            Assert.Equal(2, result.Allowed);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static List<Finding> Analyze(string code, TsDialect dialect = TsDialect.TypeScript) =>
        new TypeScriptAnalyzer(TestRules.All).Analyze("code.ts", code, dialect, TestContext.Current.CancellationToken);
}
