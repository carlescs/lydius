using Lydius.Cli.Snippets;

namespace Lydius.Cli.Tests;

public sealed class FixLocatorTests
{
    private static readonly string[] Before =
    [
        "    public byte[] Hash(byte[] data)",
        "    {",
        "        // Hash the payload.",
        "        using var md5 = MD5.Create();",
        "        return md5.ComputeHash(data);",
        "    }",
        "",
        "    public int Size => 16;",
    ];

    [Fact]
    public void Finds_the_changed_lines_where_the_snippet_was()
    {
        string[] current =
        [
            "class Hasher",
            "{",
            .. Before[..3],
            "        return SHA256.HashData(data);",
            .. Before[5..],
            "}",
        ];

        Assert.Equal((3, 9), FixLocator.Locate(Before, beforeStartLine: 3, current));
    }

    [Fact]
    public void Follows_the_code_when_lines_above_it_were_added_or_removed()
    {
        string[] current =
        [
            .. Enumerable.Range(1, 30).Select(i => $"    int F{i}() => {i};"),
            .. Before[..3],
            "        return SHA256.HashData(data);",
            .. Before[5..],
        ];

        Assert.Equal((31, 37), FixLocator.Locate(Before, beforeStartLine: 3, current));
    }

    [Fact]
    public void Includes_lines_the_fix_added()
    {
        string[] current =
        [
            .. Before[..3],
            "        ArgumentNullException.ThrowIfNull(data);",
            "        var hash = SHA256.HashData(data);",
            "        Log(hash);",
            "        return hash;",
            .. Before[5..],
        ];

        Assert.Equal((1, 10), FixLocator.Locate(Before, beforeStartLine: 1, current));
    }

    [Fact]
    public void Ignores_indentation_changes()
    {
        string[] current = [.. Before.Select(l => "\t" + l.Trim())];

        Assert.Equal((1, 8), FixLocator.Locate(Before, beforeStartLine: 1, current));
    }

    [Fact]
    public void Has_nothing_when_no_meaningful_line_is_left()
    {
        string[] current = ["{", "}", "", "namespace Other;", "class Unrelated { }"];

        Assert.Null(FixLocator.Locate(Before, beforeStartLine: 1, current));
    }

    [Fact]
    public void Prefers_the_copy_nearest_to_where_the_code_was()
    {
        string[] block = ["    public void Save()", "    {", "        Write(\"a\");", "    }"];
        string[] current = [.. block, "", .. Enumerable.Range(1, 20).Select(i => $"// {i}"), .. block];

        Assert.Equal((26, 29), FixLocator.Locate(block, beforeStartLine: 24, current));
        Assert.Equal((1, 4), FixLocator.Locate(block, beforeStartLine: 2, current));
    }

    [Fact]
    public void Caps_the_region()
    {
        // A long snippet (a whole method) with many lines added in its middle.
        string[] before = [.. Enumerable.Range(1, 50).Select(i => $"        Step{i}();")];
        string[] current = [.. before[..25], .. Enumerable.Range(1, 45).Select(i => $"        Added{i}();"), .. before[25..]];

        var (start, end) = FixLocator.Locate(before, beforeStartLine: 1, current)!.Value;

        Assert.Equal(1, start);
        Assert.Equal(FixLocator.MaxLines, end - start + 1);
    }
}
