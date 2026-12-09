using System.Text.RegularExpressions;
using System.Xml;

namespace Lydius.Coverage.Parsers;

/// <summary>
/// Reads Cobertura XML: <c>&lt;class filename&gt;</c> elements with <c>&lt;lines&gt;&lt;line number hits branch
/// condition-coverage="50% (1/2)"&gt;</c>. The lines repeated under <c>&lt;methods&gt;</c> are skipped; classes that
/// share a file (partial and nested classes) are merged.
/// </summary>
internal static partial class CoberturaParser
{
    public static ParsedReport Parse(Stream stream)
    {
        using var reader = CoverageXml.Open(stream);
        reader.MoveToContent();
        if (reader.NodeType != XmlNodeType.Element || reader.LocalName != "coverage")
        {
            throw new CoverageFormatException($"not a Cobertura report (root element <{reader.LocalName}>).");
        }

        var state = new State();
        while (!reader.EOF)
        {
            // ReadElementContentAsString (for <source>) already moves past its element.
            var moved = reader.NodeType switch
            {
                XmlNodeType.Element => state.Start(reader),
                XmlNodeType.EndElement => state.End(reader),
                _ => false,
            };
            if (!moved)
            {
                reader.Read();
            }
        }

        return new ParsedReport(CoverageFormat.Cobertura, state.Sources, [.. state.Files.Values]);
    }

    private sealed class State
    {
        private FileCoverage? current;
        private int methodsDepth = -1;

        public List<string> Sources { get; } = [];

        public Dictionary<string, FileCoverage> Files { get; } = new(StringComparer.Ordinal);

        /// <summary>Reads an element's start; true when it moved the reader past it.</summary>
        public bool Start(XmlReader reader)
        {
            switch (reader.LocalName)
            {
                case "project" when reader.Depth == 1:
                    throw new CoverageFormatException("this is a Clover report, which Lydius does not read; use Cobertura, LCOV or OpenCover.");
                case "source":
                    AddSource(reader.ReadElementContentAsString());
                    return true;
                case "class":
                    current = reader.GetAttribute("filename") is { Length: > 0 } name ? FileOf(name) : null;
                    break;
                case "methods" when !reader.IsEmptyElement:
                    methodsDepth = reader.Depth;
                    break;
                case "line" when current is not null && methodsDepth < 0:
                    AddLine(reader, current);
                    break;
            }

            return false;
        }

        public bool End(XmlReader reader)
        {
            if (reader.LocalName == "methods" && reader.Depth == methodsDepth)
            {
                methodsDepth = -1;
            }
            else if (reader.LocalName == "class")
            {
                current = null;
            }

            return false;
        }

        private void AddSource(string source)
        {
            if (source.Trim() is { Length: > 0 } trimmed)
            {
                Sources.Add(trimmed);
            }
        }

        private FileCoverage FileOf(string name)
        {
            if (!Files.TryGetValue(name, out var file))
            {
                file = new FileCoverage(name);
                Files[name] = file;
            }

            return file;
        }
    }

    private static void AddLine(XmlReader reader, FileCoverage file)
    {
        if (CoverageXml.Number(reader, "number") is not { } number || number is < 1 or > FileCoverage.MaxLine)
        {
            return;
        }

        var hits = CoverageXml.Number(reader, "hits") ?? 0;
        long branches = 0, covered = 0;
        if (string.Equals(reader.GetAttribute("branch"), "true", StringComparison.OrdinalIgnoreCase)
            && reader.GetAttribute("condition-coverage") is { } conditions
            && ConditionCoverage().Match(conditions) is { Success: true } match)
        {
            covered = CoverageXml.Number(match.Groups["covered"].Value) ?? 0;
            branches = CoverageXml.Number(match.Groups["total"].Value) ?? 0;
        }

        file.Add((int)number, LineCoverage.Of(hits, branches, covered));
    }

    [GeneratedRegex(@"\((?<covered>\d+)\s*/\s*(?<total>\d+)\)")]
    private static partial Regex ConditionCoverage();
}
