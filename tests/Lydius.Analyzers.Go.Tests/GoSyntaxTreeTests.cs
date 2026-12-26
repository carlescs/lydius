using Lydius.Analyzers.Go.Syntax;

namespace Lydius.Analyzers.Go.Tests;

public sealed class GoSyntaxTreeTests
{
    private const string Imports = """
        package app

        import (
            "crypto/md5"
            weak "crypto/sha1"
            "github.com/golang-jwt/jwt/v5"
            _ "embed"
            . "strings"
        )

        """;

    [Theory]
    [InlineData("md5.New()", "crypto/md5.New")]
    [InlineData("weak.New()", "crypto/sha1.New")] // imported under another name
    [InlineData("jwt.Parse(s, f)", "github.com/golang-jwt/jwt/v5.Parse")] // the major version is not the name
    [InlineData("sha1.New()", null)] // the import has another name
    [InlineData("other.New()", null)] // not imported
    [InlineData("local()", null)]
    public void Resolve_follows_the_imports(string call, string? expected)
    {
        using var tree = GoSyntaxTree.Parse($"{Imports}func f() {{ {call} }}");

        Assert.Equal(expected, tree.Resolve(tree.Nodes("call_expression").Single().Field("function")));
    }

    [Theory]
    [InlineData("func f(md5 hasher) { md5.New() }", null)] // a parameter hides the package
    [InlineData("func f() { md5 := hasher{}; md5.New() }", null)]
    [InlineData("func f() { md5.New(); md5 := hasher{}; _ = md5 }", "crypto/md5.New")] // declared later
    [InlineData("func g(md5 hasher) {}\nfunc f() { md5.New() }", "crypto/md5.New")] // in another function
    public void Variables_hide_packages_of_the_same_name(string code, string? expected)
    {
        using var tree = GoSyntaxTree.Parse(Imports + code);

        Assert.Equal(expected, tree.Resolve(tree.Nodes("call_expression").Single().Field("function")));
    }

    [Theory]
    [InlineData("*md5.Digest")]
    [InlineData("md5.Digest")]
    [InlineData("md5.Digest[int]")]
    public void Types_resolve_through_pointers_and_type_arguments(string type)
    {
        using var tree = GoSyntaxTree.Parse($"{Imports}func f(d {type}) {{}}");

        Assert.Equal("crypto/md5.Digest", tree.Resolve(tree.Nodes("parameter_declaration").Single().Field("type")));
    }

    [Theory]
    [InlineData("net/http", "http")]
    [InlineData("github.com/golang-jwt/jwt/v5", "jwt")]
    [InlineData("gopkg.in/yaml.v3", "yaml")]
    [InlineData("github.com/redis/go-redis/v9", "redis")]
    public void Packages_get_their_usual_name(string path, string name) => Assert.Equal(name, GoSyntaxTree.DefaultName(path));

    [Theory]
    [InlineData("\"a\\\"b\\n\"", "a\"b\n")]
    [InlineData("`a\\n`", "a\\n")]
    [InlineData("(\"a\")", "a")]
    [InlineData("a", null)]
    public void String_values_unescape_literals_and_keep_raw_strings(string expression, string? value)
    {
        using var tree = GoSyntaxTree.Parse($"package a\n\nvar s = {expression}\n");

        Assert.Equal(value, GoSyntaxTree.StringValue(tree.Nodes("var_spec").Single().Field("value")!.NamedChildren.First()));
    }

    [Theory]
    [InlineData("a.go", true, false)]
    [InlineData("src/a_test.go", true, true)]
    [InlineData("go.mod", false, false)]
    public void Files_are_told_by_their_name(string path, bool isGo, bool isTest)
    {
        using var tree = GoSyntaxTree.Parse("package a", path);

        Assert.Equal((isGo, isTest, "a"), (GoSyntaxTree.IsGoFile(path), tree.IsTest, tree.Package));
    }
}
