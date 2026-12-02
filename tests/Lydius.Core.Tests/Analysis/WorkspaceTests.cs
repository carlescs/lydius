using Lydius.Core.Analysis;

namespace Lydius.Core.Tests.Analysis;

public sealed class WorkspaceTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("lydius-ws-").FullName;

    [Fact]
    public void Skips_build_output_and_honours_gitignore_files()
    {
        Write(".gitignore", "*.env\n!example.env\nlogs/\n");
        Write("web/.gitignore", "/dist\n");
        Write(".git/info/exclude", "scratch.txt\n");
        Write("app.env");
        Write("example.env");
        Write("logs/today.txt");
        Write("web/dist/main.js");
        Write("web/src/dist/keep.js");
        Write("web/src/main.ts");
        Write("scratch.txt");
        Write("bin/Debug/app.dll");
        Write("node_modules/x/index.js");
        Write(".git/config");

        Assert.Equal(
            [".gitignore", "example.env", "web/.gitignore", "web/src/dist/keep.js", "web/src/main.ts"],
            Files(AnalyzerOptions.Default));
    }

    [Fact]
    public void Gitignore_can_be_turned_off_and_excludes_still_apply()
    {
        Write(".gitignore", "*.env\n");
        Write("app.env");
        Write("samples/demo.txt");

        Assert.Equal(
            [".gitignore", "app.env"],
            Files(new AnalyzerOptions { RespectGitIgnore = false, Exclude = ["samples/**"] }));
    }

    [Fact]
    public void Find_files_matches_the_exact_name()
    {
        Write(".gitignore", "vendor/\n");
        Write("a/packages.lock.json");
        Write("vendor/packages.lock.json");
        Write("a/packages.lock.json.bak");

        var found = new Workspace(root).FindFiles("packages.lock.json", AnalyzerOptions.Default);

        Assert.Equal([Path.Combine(root, "a", "packages.lock.json")], found);
    }

    [Fact]
    public void Skips_symbolic_links()
    {
        Write("real/file.txt");
        Directory.CreateSymbolicLink(Path.Combine(root, "link"), Path.Combine(root, "real"));
        File.CreateSymbolicLink(Path.Combine(root, "file-link.txt"), Path.Combine(root, "real", "file.txt"));

        Assert.Equal(["real/file.txt"], Files(AnalyzerOptions.Default));
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private string[] Files(AnalyzerOptions options)
    {
        var workspace = new Workspace(root);
        return [.. workspace.EnumerateFiles(options).Select(workspace.GetRelativePath).Order(StringComparer.Ordinal)];
    }

    private void Write(string relativePath, string content = "x")
    {
        var path = Path.Combine(root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
