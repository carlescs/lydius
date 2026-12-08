using Lydius.Analyzers.TypeScript.Syntax;

namespace Lydius.Analyzers.TypeScript.Tests;

public sealed class TsSyntaxTreeTests
{
    [Theory]
    [InlineData("a.ts", TsDialect.TypeScript)]
    [InlineData("a.mts", TsDialect.TypeScript)]
    [InlineData("a.cts", TsDialect.TypeScript)]
    [InlineData("A.TSX", TsDialect.Tsx)]
    [InlineData("a.js", TsDialect.JavaScript)]
    [InlineData("a.jsx", TsDialect.JavaScript)]
    [InlineData("a.mjs", TsDialect.JavaScript)]
    [InlineData("a.cjs", TsDialect.JavaScript)]
    public void The_dialect_follows_the_extension(string path, TsDialect dialect) => Assert.Equal(dialect, TsSyntaxTree.DialectFor(path));

    [Theory]
    [InlineData("a.cs")]
    [InlineData("a.json")]
    [InlineData("README")]
    public void Other_files_have_no_dialect(string path) => Assert.Null(TsSyntaxTree.DialectFor(path));

    [Theory]
    [InlineData("import { exec as run } from 'child_process'; run(x);", "run(x)")]
    [InlineData("import * as cp from 'node:child_process'; cp.exec(x);", "cp.exec(x)")]
    [InlineData("import cp from 'child_process'; cp.exec(x);", "cp.exec(x)")]
    [InlineData("import cp = require('child_process'); cp.exec(x);", "cp.exec(x)")]
    [InlineData("const cp = require('child_process'); cp.exec(x);", "cp.exec(x)")]
    [InlineData("const { exec } = require('child_process'); exec(x);", "exec(x)")]
    [InlineData("const { exec: run } = require('node:child_process'); run(x);", "run(x)")]
    [InlineData("const exec = require('child_process').exec; exec(x);", "exec(x)")]
    [InlineData("require('child_process').exec(x);", "require('child_process').exec(x)")]
    [InlineData("async function f() { const cp = await import('child_process'); cp.exec(x); }", "cp.exec(x)")]
    public void Calls_resolve_through_imports_and_require(string code, string call)
    {
        using var tree = TsSyntaxTree.Parse(code, TsDialect.TypeScript);
        var node = tree.Root.Descendants("call_expression").Single(c => c.Text == call);

        Assert.Equal(new ImportedName("child_process", "exec"), tree.Resolve(node.Field("function")!));
    }

    [Theory]
    [InlineData("function exec(s: string) {} exec(x);", "exec(x)")]
    [InlineData("import { exec } from './exec'; obj.exec(x);", "obj.exec(x)")]
    public void Other_calls_do_not_resolve_to_child_process(string code, string call)
    {
        using var tree = TsSyntaxTree.Parse(code, TsDialect.TypeScript);
        var node = tree.Root.Descendants("call_expression").Single(c => c.Text == call);

        Assert.NotEqual("child_process", tree.Resolve(node.Field("function")!)?.Module);
    }

    [Theory]
    [InlineData("'a\\'b'", "a'b")]
    [InlineData("\"line\\n\"", "line\n")]
    [InlineData("`plain`", "plain")]
    [InlineData("('wrapped' as string)", "wrapped")]
    public void String_values_are_read_from_literals(string expression, string value)
    {
        using var tree = TsSyntaxTree.Parse($"const v = {expression};", TsDialect.TypeScript);

        Assert.Equal(value, TsSyntaxTree.StringValue(tree.Root.Descendants("variable_declarator").Single().Field("value")!));
    }

    [Theory]
    [InlineData("`a${b}`")]
    [InlineData("'a' + b")]
    [InlineData("b")]
    public void Strings_built_at_run_time_have_no_value(string expression)
    {
        using var tree = TsSyntaxTree.Parse($"const v = {expression};", TsDialect.TypeScript);

        Assert.Null(TsSyntaxTree.StringValue(tree.Root.Descendants("variable_declarator").Single().Field("value")!));
    }

    [Fact]
    public void Lines_are_one_based_and_text_survives_non_ascii_characters()
    {
        using var tree = TsSyntaxTree.Parse("// café ☕\nconst greeting = 'olá';\n", TsDialect.TypeScript);
        var declarator = tree.Root.Descendants("variable_declarator").Single();

        Assert.Equal((2, 2), (declarator.StartLine, declarator.EndLine));
        Assert.Equal("greeting = 'olá'", declarator.Text);
    }
}
