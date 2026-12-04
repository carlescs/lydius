using Lydius.Cli.Reporting;

namespace Lydius.Cli.Tests;

public sealed class UnifiedDiffTests
{
    [Fact]
    public void Added_lines_are_numbered_in_the_new_file_across_hunks()
    {
        const string diff = """
            @@ -1,4 +1,5 @@
             keep 1
            -removed
            +added 2
            +added 3
             keep 4
            \ No newline at end of file
            @@ -20,2 +21,3 @@ class Foo
             keep 21
            +added 22
             keep 23
            """;

        Assert.Equal([2, 3, 22], UnifiedDiff.AddedLines(diff.ReplaceLineEndings("\n")).Order());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Binary files differ\n")]
    public void Diffs_without_hunks_add_nothing(string? diff) => Assert.Empty(UnifiedDiff.AddedLines(diff));

    [Fact]
    public void New_files_start_at_line_one() =>
        Assert.Equal([1, 2], UnifiedDiff.AddedLines("@@ -0,0 +1,2 @@\n+a\n+b\n").Order());
}
