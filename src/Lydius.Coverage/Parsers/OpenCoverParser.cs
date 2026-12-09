using System.Xml;

namespace Lydius.Coverage.Parsers;

/// <summary>
/// Reads OpenCover XML (OpenCover, coverlet's <c>opencover</c> format): each module lists its <c>&lt;File uid fullPath&gt;</c>,
/// and its methods' <c>&lt;SequencePoint vc sl fileid&gt;</c> and <c>&lt;BranchPoint vc sl fileid&gt;</c>. A sequence point
/// counts for its first line (<c>sl</c>), as other tools that import OpenCover do. Skipped modules and methods
/// (<c>skippedDueTo</c>) are left out.
/// </summary>
internal static class OpenCoverParser
{
    public static ParsedReport Parse(Stream stream)
    {
        using var reader = CoverageXml.Open(stream);
        reader.MoveToContent();
        if (reader.NodeType != XmlNodeType.Element || reader.LocalName != "CoverageSession")
        {
            throw new CoverageFormatException($"not an OpenCover report (root element <{reader.LocalName}>).");
        }

        var state = new State();
        while (reader.Read())
        {
            state.Read(reader);
        }

        return new ParsedReport(CoverageFormat.OpenCover, [], state.Finish());
    }

    private sealed class State
    {
        private readonly Dictionary<string, FileCoverage> files = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> paths = new(StringComparer.Ordinal); // uid -> path, per module
        private readonly Dictionary<(string Path, int Line), (long Total, long Covered)> branches = [];
        private int skipDepth = -1;
        private string? methodFile;

        public void Read(XmlReader reader)
        {
            if (skipDepth >= 0)
            {
                if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == skipDepth)
                {
                    skipDepth = -1;
                }

                return;
            }

            if (reader.NodeType == XmlNodeType.Element)
            {
                Start(reader);
            }
        }

        /// <summary>The files; branch points add to the line their sequence point already made coverable.</summary>
        public List<FileCoverage> Finish()
        {
            foreach (var ((path, line), (total, covered)) in branches)
            {
                var file = FileOf(path);
                var hits = file.Lines.TryGetValue(line, out var existing) ? existing.Hits : HitsOf(covered);
                file.Lines[line] = LineCoverage.Of(hits, total, covered);
            }

            return [.. files.Values];
        }

        private void Start(XmlReader reader)
        {
            switch (reader.LocalName)
            {
                case "Module" or "Method" when reader.GetAttribute("skippedDueTo") is { Length: > 0 }:
                    skipDepth = reader.IsEmptyElement ? -1 : reader.Depth;
                    break;
                case "Module":
                    paths.Clear();
                    break;
                case "File" when reader.GetAttribute("uid") is { } uid && reader.GetAttribute("fullPath") is { Length: > 0 } fullPath:
                    paths[uid] = fullPath;
                    break;
                case "Method":
                    methodFile = null;
                    break;
                case "FileRef":
                    methodFile = reader.GetAttribute("uid");
                    break;
                case "SequencePoint":
                    AddSequencePoint(reader);
                    break;
                case "BranchPoint":
                    AddBranchPoint(reader);
                    break;
            }
        }

        private void AddSequencePoint(XmlReader reader)
        {
            if (PointLocation(reader, paths, methodFile) is var (path, line))
            {
                FileOf(path).Add(line, LineCoverage.Of(CoverageXml.Number(reader, "vc") ?? 0, 0, 0));
            }
        }

        private void AddBranchPoint(XmlReader reader)
        {
            if (PointLocation(reader, paths, methodFile) is var (path, line))
            {
                var taken = (CoverageXml.Number(reader, "vc") ?? 0) > 0 ? 1 : 0;
                var (total, covered) = branches.GetValueOrDefault((path, line));
                branches[(path, line)] = (total + 1, covered + taken);
            }
        }

        private FileCoverage FileOf(string path)
        {
            if (!files.TryGetValue(path, out var file))
            {
                file = new FileCoverage(path);
                files[path] = file;
            }

            return file;
        }

        private static int HitsOf(long coveredBranches) => coveredBranches > 0 ? 1 : 0;
    }

    private static (string Path, int Line)? PointLocation(XmlReader reader, Dictionary<string, string> paths, string? methodFile)
    {
        var uid = reader.GetAttribute("fileid") ?? methodFile;
        if (uid is null || !paths.TryGetValue(uid, out var path))
        {
            return null;
        }

        return CoverageXml.Number(reader, "sl") is { } line and >= 1 and <= FileCoverage.MaxLine ? (path, (int)line) : null;
    }
}
