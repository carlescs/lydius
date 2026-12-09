using Lydius.Cli.Git;

namespace Lydius.Cli.Tests;

public sealed class ChangedLinesTests
{
    [Fact]
    public void Reads_the_added_lines_of_every_file()
    {
        const string diff = """
            diff --git src/a.cs src/a.cs
            index 1111111..2222222 100644
            --- src/a.cs
            +++ src/a.cs
            @@ -2 +2 @@ class A
            -old
            +new
            @@ -10,0 +11,3 @@
            ++++ content that looks like a header
            +--- and like a removal
            +three
            diff --git src/gone.cs src/gone.cs
            deleted file mode 100644
            --- src/gone.cs
            +++ /dev/null
            @@ -1,2 +0,0 @@
            -x
            -y
            diff --git "src/tab\there.ts" "src/tab\there.ts"
            new file mode 100644
            --- /dev/null
            +++ "src/tab\there.ts"
            @@ -0,0 +1,2 @@
            +one
            +two
            diff --git src/only-removed.cs src/only-removed.cs
            --- src/only-removed.cs
            +++ src/only-removed.cs
            @@ -4,2 +3,0 @@
            -a
            -b
            """;

        var lines = ChangedLines.Parse(diff.ReplaceLineEndings("\n"));

        Assert.Equal(["src/a.cs", "src/tab\there.ts"], lines.Keys.Order(StringComparer.Ordinal));
        Assert.Equal([2, 11, 12, 13], lines["src/a.cs"].Order());
        Assert.Equal([1, 2], lines["src/tab\there.ts"].Order());
    }

    [Fact]
    public void Reads_nothing_from_an_empty_diff() => Assert.Empty(ChangedLines.Parse(string.Empty));
}
