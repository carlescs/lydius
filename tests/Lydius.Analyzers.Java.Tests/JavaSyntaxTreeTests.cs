using Lydius.Analyzers.Java.Syntax;

namespace Lydius.Analyzers.Java.Tests;

public sealed class JavaSyntaxTreeTests
{
    private const string Source = """"
        package com.example.app;

        import java.security.MessageDigest;
        import javax.crypto.*;
        import static org.apache.commons.codec.digest.DigestUtils.md5Hex;
        import static java.util.Objects.*;

        class A {
            String s = "a\"b\n";
            String block = """
                hello""";
        }
        """";

    [Theory]
    [InlineData("MessageDigest", "java.security.MessageDigest", true)]  // imported by name
    [InlineData("java.security.MessageDigest", "java.security.MessageDigest", true)] // written out
    [InlineData("Cipher", "javax.crypto.Cipher", true)] // imported with its package
    [InlineData("Runtime", "java.lang.Runtime", true)] // java.lang
    [InlineData("Helper", "com.example.app.Helper", true)] // the file's own package
    [InlineData("MessageDigest", "com.other.MessageDigest", false)] // imported from elsewhere
    [InlineData("Random", "java.util.Random", false)] // not imported
    [InlineData("List<String>", "java.util.List", false)]
    public void IsType_follows_the_package_and_imports(string type, string qualifiedName, bool expected)
    {
        using var tree = JavaSyntaxTree.Parse(Source + $"\nclass B {{ {type} field; }}");
        var field = tree.Root.Descendants("field_declaration").Last();

        Assert.Equal(expected, tree.IsType(field.Field("type"), qualifiedName));
    }

    [Fact]
    public void Generic_types_are_matched_by_their_name()
    {
        using var tree = JavaSyntaxTree.Parse("import java.util.List;\nclass B { List<String> items; }");

        Assert.True(tree.IsType(tree.Root.Descendants("field_declaration").Single().Field("type"), "java.util.List"));
    }

    [Fact]
    public void Static_imports_name_their_members()
    {
        using var tree = JavaSyntaxTree.Parse(Source);

        Assert.Equal("com.example.app", tree.Package);
        Assert.Equal("org.apache.commons.codec.digest.DigestUtils.md5Hex", tree.StaticImport("md5Hex"));
        Assert.Equal("java.util.Objects.requireNonNull", tree.StaticImport("requireNonNull"));
        Assert.Equal(["javax.crypto"], tree.WildcardImports);
    }

    [Fact]
    public void String_values_unescape_literals_and_read_text_blocks()
    {
        using var tree = JavaSyntaxTree.Parse(Source);
        var values = tree.Root.Descendants("string_literal").Select(JavaSyntaxTree.StringValue).ToList();

        Assert.Equal("a\"b\n", values[0]);
        Assert.Contains("hello", values[1], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("A.java", true)]
    [InlineData("src/B.JAVA", true)]
    [InlineData("C.kt", false)]
    [InlineData("D.class", false)]
    public void Only_java_files_are_java(string path, bool expected) => Assert.Equal(expected, JavaSyntaxTree.IsJavaFile(path));
}
