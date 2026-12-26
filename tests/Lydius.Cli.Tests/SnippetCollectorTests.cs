using Lydius.Analyzers.Secrets;
using Lydius.Cli.Snippets;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Cli.Tests;

public sealed class SnippetCollectorTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("lydius-snippets-").FullName;

    private static readonly string[] Lines = [.. Enumerable.Range(1, 100).Select(i => $"line {i}")];

    [Fact]
    public void Takes_context_around_the_finding_lines()
    {
        var snippet = SnippetCollector.Extract(Lines, Finding(start: 10, end: 12));

        Assert.Equal(6, snippet!.StartLine);
        Assert.Equal([.. Enumerable.Range(6, 11).Select(i => $"line {i}")], snippet.Text.Split('\n'));
    }

    [Fact]
    public void Stops_at_the_start_and_end_of_the_file()
    {
        Assert.Equal((1, "line 1\nline 2\nline 3"), Pair(SnippetCollector.Extract(Lines[..3], Finding(start: 1))));
        Assert.Equal((96, "line 96\nline 97\nline 98\nline 99\nline 100"), Pair(SnippetCollector.Extract(Lines, Finding(start: 100))));
    }

    [Fact]
    public void Caps_long_findings_and_long_lines()
    {
        var lines = Lines.Select(l => l + new string('x', 400)).ToArray();

        var snippet = SnippetCollector.Extract(lines, Finding(start: 10, end: 90))!;

        var text = snippet.Text.Split('\n');
        Assert.Equal(SnippetCollector.MaxLines, text.Length);
        Assert.All(text, l => Assert.Equal(SnippetCollector.MaxLineLength + 1, l.Length));
        Assert.EndsWith("…", text[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Has_nothing_for_lines_outside_the_file()
    {
        Assert.Null(SnippetCollector.Extract(Lines[..3], Finding(start: 4)));
    }

    [Fact]
    public void Extracts_the_full_snippet_range_beyond_MaxLines_when_requested()
    {
        var lines = Lines.Select((l, i) => i == 44 ? l + " " + new string('y', 400) : l).ToArray();
        var finding = Finding(start: 10, end: 11) with { SnippetLines = new LineRange(10, 75) };

        var snippet = SnippetCollector.Extract(lines, finding)!;

        var extracted = snippet.Text.Split('\n');
        Assert.Equal(10, snippet.StartLine);
        Assert.Equal(66, extracted.Length);
        Assert.Equal("line 10", extracted[0]);
        Assert.Equal("line 75", extracted[^1]);
        Assert.Equal(SnippetCollector.MaxLineLength + 1, extracted[35].Length);
        Assert.EndsWith("…", extracted[35], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("csharp/hardcoded-credential")]
    [InlineData("typescript/hardcoded-credential")]
    [InlineData("java/hardcoded-credential")]
    [InlineData("go/hardcoded-credential")]
    public async Task Masks_credential_lines_in_every_snippet_of_the_file(string ruleId)
    {
        // Line 2 is a credential finding's; the weak hash on line 4 has it in its context.
        await File.WriteAllTextAsync(
            Path.Combine(root, "A.cs"),
            "var user = \"svc\";\nvar pwd = \"a\\\"b\" + 'c' + `d`;\nvar next = \"kept\";\nvar hash = MD5(\"x\");\n",
            TestContext.Current.CancellationToken);
        var credential = Finding(start: 2, path: "A.cs") with { RuleId = ruleId };
        var hash = Finding(start: 4, path: "A.cs");

        var snippets = await SnippetCollector.CollectAsync(root, [credential, hash], [], TestContext.Current.CancellationToken);

        const string Expected = "var user = \"svc\";\nvar pwd = \"****\" + '*' + `*`;\nvar next = \"kept\";\nvar hash = MD5(\"x\");";
        Assert.Equal(Expected, snippets[credential].Text);
        Assert.Equal(Expected, snippets[hash].Text);
    }

    [Fact]
    public async Task Skips_findings_without_a_line_files_outside_the_root_and_missing_files()
    {
        await File.WriteAllTextAsync(Path.Combine(root, "a.txt"), "one\r\ntwo\r\n", TestContext.Current.CancellationToken);
        var inside = Finding(start: 2, path: "a.txt");
        Finding[] skipped = [Finding(start: null, path: "a.txt"), Finding(start: 1, path: "../outside.txt"), Finding(start: 1, path: "missing.txt")];

        var snippets = await SnippetCollector.CollectAsync(root, [inside, .. skipped], [], TestContext.Current.CancellationToken);

        Assert.Equal((1, "one\ntwo"), Pair(Assert.Single(snippets, s => ReferenceEquals(s.Key, inside)).Value));
        Assert.Single(snippets);
    }

    [Fact]
    public async Task Collects_the_code_that_now_stands_where_a_fixed_finding_was()
    {
        await File.WriteAllTextAsync(
            Path.Combine(root, "A.cs"),
            "class A\n{\n    // header\n    byte[] Hash(byte[] b) => SHA256.HashData(b);\n    int Size => 32;\n}\n",
            TestContext.Current.CancellationToken);
        var before = new CodeSnippet(1, "class A\n{\n    byte[] Hash(byte[] b) => MD5.HashData(b);\n    int Size => 32;\n}");

        var fixes = await SnippetCollector.CollectFixesAsync(
            root, [new FixedFindingCode(7, "csharp/weak-hash", "A.cs", 3, null, before)], [], [], TestContext.Current.CancellationToken);

        var fix = Assert.Single(fixes);
        Assert.Equal((7L, false), (fix.FindingId, fix.FileRemoved));
        Assert.Equal(1, fix.Snippet!.StartLine);
        Assert.Equal("class A\n{\n    // header\n    byte[] Hash(byte[] b) => SHA256.HashData(b);\n    int Size => 32;\n}", fix.Snippet.Text);
    }

    [Fact]
    public async Task Reports_a_removed_file_and_skips_code_that_is_gone()
    {
        await File.WriteAllTextAsync(Path.Combine(root, "B.cs"), "namespace Other;\n", TestContext.Current.CancellationToken);
        var before = new CodeSnippet(1, "class A\n{\n    byte[] Hash(byte[] b) => MD5.HashData(b);\n}");

        var fixes = await SnippetCollector.CollectFixesAsync(
            root,
            [
                new FixedFindingCode(1, "csharp/weak-hash", "Gone.cs", 3, null, before),
                new FixedFindingCode(2, "csharp/weak-hash", "B.cs", 3, null, before),
                new FixedFindingCode(3, "csharp/weak-hash", "../Outside.cs", 3, null, before),
            ],
            [],
            [],
            TestContext.Current.CancellationToken);

        var fix = Assert.Single(fixes);
        Assert.Equal((1L, null, true), (fix.FindingId, fix.Snippet, fix.FileRemoved));
    }

    [Fact]
    public async Task Masks_string_literals_where_a_hard_coded_credential_was_fixed()
    {
        // Renaming the constant silences the rule; the value is still there and must not be uploaded.
        await File.WriteAllTextAsync(
            Path.Combine(root, "C.cs"),
            "class C\n{\n    const string Secret = \"hunt\" + \"er2\";\n    string Name => \"c\";\n}\n",
            TestContext.Current.CancellationToken);
        var before = new CodeSnippet(1, "class C\n{\n    const string Password = \"*******\";\n    string Name => \"c\";\n}");

        var fixes = await SnippetCollector.CollectFixesAsync(
            root, [new FixedFindingCode(4, "csharp/hardcoded-credential", "C.cs", 3, null, before)], [], [], TestContext.Current.CancellationToken);

        Assert.Equal(
            "class C\n{\n    const string Secret = \"****\" + \"***\";\n    string Name => \"*\";\n}",
            Assert.Single(fixes).Snippet!.Text);
    }

    [Fact]
    public async Task Masks_secrets_and_this_scans_credential_lines_in_fix_code()
    {
        var key = FakeSecrets.Get("stripe-secret-key");
        await File.WriteAllTextAsync(
            Path.Combine(root, "D.cs"),
            $"class D\n{{\n    const string Pwd = \"abc\";\n    byte[] Hash(byte[] b) => SHA256.HashData(b);\n    const string Key = \"{key}\";\n}}\n",
            TestContext.Current.CancellationToken);
        var before = new CodeSnippet(1, "class D\n{\n    const string Pwd = \"***\";\n    byte[] Hash(byte[] b) => MD5.HashData(b);\n    const string Key = \"x\";\n}");
        var credential = Finding(start: 3, path: "D.cs") with { RuleId = "csharp/hardcoded-credential" };

        var fixes = await SnippetCollector.CollectFixesAsync(
            root, [new FixedFindingCode(5, "csharp/weak-hash", "D.cs", 3, null, before)], [credential], [StripeKey], TestContext.Current.CancellationToken);

        var text = Assert.Single(fixes).Snippet!.Text;
        Assert.DoesNotContain(key, text, StringComparison.Ordinal);
        Assert.Contains("const string Pwd = \"***\";", text, StringComparison.Ordinal);
    }

    /// <summary>A stand-in for the Stripe rule (this project does not reference the rule plugins).</summary>
    private static readonly SecretRule StripeKey = new(
        "secret/stripe-secret-key", "Stripe secret key", Severity.Critical, new("(?<secret>" + "sk_" + "live_[0-9a-zA-Z]{24,})"), ["sk_" + "live_"]);

    public void Dispose() => Directory.Delete(root, recursive: true);

    private static (int, string) Pair(CodeSnippet? snippet) => (snippet!.StartLine, snippet.Text);

    private static Finding Finding(int? start, int? end = null, string path = "src/A.cs") => new()
    {
        RuleId = "csharp/weak-hash",
        Kind = FindingKind.Sast,
        Severity = Severity.Medium,
        Message = "m",
        Location = new SourceLocation(path, start, end),
        Fingerprint = Fingerprint.Compute("csharp/weak-hash", path, null, $"{start}"),
    };
}
