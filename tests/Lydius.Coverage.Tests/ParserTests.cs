using System.Text;
using Lydius.Coverage.Parsers;
using Lydius.Testing;

namespace Lydius.Coverage.Tests;

public class ParserTests
{
    private static string Report(string name) => TestPaths.Fixture("coverage", "reports", name);

    private static Dictionary<int, LineCoverage> Lines(ParsedReport report, string path) =>
        report.Files.Single(f => f.Path == path).Lines.ToDictionary();

    [Fact]
    public void Cobertura_reads_class_lines_once_and_merges_classes_of_one_file()
    {
        var report = CoverageReader.Parse(Report("coverage.cobertura.xml"));

        Assert.Equal(CoverageFormat.Cobertura, report.Format);
        Assert.Equal(["/home/runner/work/app/app/src/"], report.SourceRoots);
        Assert.Equal(
            new Dictionary<int, LineCoverage>
            {
                [7] = new(3),
                [12] = new(2, 2, 1),
                [13] = new(2),
                [15] = new(0),
                [18] = new(2),
                [23] = new(0),
            },
            Lines(report, "Calc/Calculator.cs"));
        Assert.Contains(report.Files, f => f.Path == "Calc/Deleted.cs");
    }

    [Fact]
    public void Cobertura_rejects_clover_reports()
    {
        const string clover = """<?xml version="1.0"?><coverage generated="1" clover="4.4"><project timestamp="1"></project></coverage>""";

        var ex = Assert.Throws<CoverageFormatException>(() => CoberturaParser.Parse(Stream(clover)));

        Assert.Contains("Clover", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Cobertura_never_expands_external_entities()
    {
        const string xxe = """
            <?xml version="1.0"?>
            <!DOCTYPE coverage [<!ENTITY secret SYSTEM "file:///etc/passwd">]>
            <coverage><sources><source>&secret;</source></sources><packages /></coverage>
            """;

        // The DTD is ignored, so the entity is undeclared: the report is refused, the file never read.
        Assert.Throws<System.Xml.XmlException>(() => CoberturaParser.Parse(Stream(xxe)));
    }

    [Fact]
    public void Cobertura_tolerates_decimal_and_missing_counts()
    {
        const string xml = """
            <coverage><packages><package><classes><class filename="a.py"><lines>
              <line number="1" hits="2.0"/>
              <line number="2"/>
              <line number="x" hits="1"/>
              <line number="3" hits="-4" branch="true" condition-coverage="100% (3/2)"/>
            </lines></class></classes></package></packages></coverage>
            """;

        var report = CoberturaParser.Parse(Stream(xml));

        Assert.Equal(
            new Dictionary<int, LineCoverage> { [1] = new(2), [2] = new(0), [3] = new(0, 2, 2) },
            Lines(report, "a.py"));
    }

    [Fact]
    public void Lcov_merges_records_of_one_file_and_counts_branches()
    {
        var report = CoverageReader.Parse(Report("lcov.info"));

        Assert.Equal(CoverageFormat.Lcov, report.Format);
        Assert.Equal(
            new Dictionary<int, LineCoverage> { [2] = new(5), [5] = new(1, 2, 1), [6] = new(2), [8] = new(0) },
            Lines(report, "/builds/group/app/web/math.ts"));
    }

    [Fact]
    public void Lcov_keeps_a_last_record_without_end_of_record()
    {
        var report = LcovParser.Parse(new StringReader("SF:a.js\nDA:1,1\nDA:2,0,abc\n"));

        Assert.Equal(new Dictionary<int, LineCoverage> { [1] = new(1), [2] = new(0) }, Lines(report, "a.js"));
    }

    [Fact]
    public void Lcov_rejects_text_without_records() =>
        Assert.Throws<CoverageFormatException>(() => LcovParser.Parse(new StringReader("hello\n")));

    [Fact]
    public void OpenCover_reads_sequence_and_branch_points_and_skips_what_was_skipped()
    {
        var report = CoverageReader.Parse(Report("coverage.opencover.xml"));

        Assert.Equal(CoverageFormat.OpenCover, report.Format);
        var file = Assert.Single(report.Files);
        Assert.Equal(@"C:\agent\_work\1\s\src\Calc\Calculator.cs", file.Path);
        Assert.Equal(
            new Dictionary<int, LineCoverage> { [7] = new(1), [12] = new(1, 2, 2), [15] = new(1), [20] = new(0) },
            file.Lines.ToDictionary());
    }

    [Theory]
    [InlineData("<?xml version=\"1.0\"?>\n<!DOCTYPE coverage SYSTEM \"x.dtd\">\n<coverage line-rate=\"1\">", CoverageFormat.Cobertura)]
    [InlineData("\uFEFF<CoverageSession xmlns:xsd=\"x\">", CoverageFormat.OpenCover)]
    [InlineData("<!-- generated --><coverage>", CoverageFormat.Cobertura)]
    [InlineData("TN:\nSF:/a.ts\n", CoverageFormat.Lcov)]
    [InlineData("\n\nSF:a.ts\n", CoverageFormat.Lcov)]
    public void Detects_formats_by_content(string head, CoverageFormat expected) =>
        Assert.Equal(expected, CoverageFormatDetector.Detect(head));

    [Theory]
    [InlineData("<report name=\"jacoco\">")]
    [InlineData("{\"total\": {}}")]
    [InlineData("mode: set\n")]
    [InlineData("")]
    public void Detects_nothing_in_other_files(string head) => Assert.Null(CoverageFormatDetector.Detect(head));

    [Fact]
    public void Merging_a_line_adds_hits_and_keeps_the_most_branches()
    {
        Assert.Equal(new LineCoverage(5, 4, 3), new LineCoverage(2, 4, 1).Merge(new LineCoverage(3, 2, 3)));
        Assert.Equal(int.MaxValue, new LineCoverage(int.MaxValue).Merge(new LineCoverage(1)).Hits);
    }

    private static MemoryStream Stream(string text) => new(Encoding.UTF8.GetBytes(text));
}
