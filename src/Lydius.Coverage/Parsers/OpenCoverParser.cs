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

        var files = new Dictionary<string, FileCoverage>(StringComparer.Ordinal);
        var paths = new Dictionary<string, string>(StringComparer.Ordinal); // uid -> path, per module
        var branches = new Dictionary<(string Path, int Line), (long Total, long Covered)>();
        var skipDepth = -1;
        string? methodFile = null;

        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == skipDepth)
            {
                skipDepth = -1;
                continue;
            }

            if (reader.NodeType != XmlNodeType.Element || skipDepth >= 0)
            {
                continue;
            }

            switch (reader.LocalName)
            {
                case "Module" or "Method" when reader.GetAttribute("skippedDueTo") is { Length: > 0 }:
                    if (!reader.IsEmptyElement)
                    {
                        skipDepth = reader.Depth;
                    }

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
                    if (PointLocation(reader, paths, methodFile) is var (path, line))
                    {
                        FileOf(files, path).Add(line, LineCoverage.Of(CoverageXml.Number(reader, "vc") ?? 0, 0, 0));
                    }

                    break;
                case "BranchPoint":
                    if (PointLocation(reader, paths, methodFile) is var (branchPath, branchLine))
                    {
                        var taken = (CoverageXml.Number(reader, "vc") ?? 0) > 0 ? 1 : 0;
                        var (total, covered) = branches.GetValueOrDefault((branchPath, branchLine));
                        branches[(branchPath, branchLine)] = (total + 1, covered + taken);
                    }

                    break;
            }
        }

        // Branch points add to the line their sequence point already made coverable.
        foreach (var ((path, line), (total, covered)) in branches)
        {
            var file = FileOf(files, path);
            var hits = file.Lines.TryGetValue(line, out var existing) ? existing.Hits : covered > 0 ? 1 : 0;
            file.Lines[line] = LineCoverage.Of(hits, total, covered);
        }

        return new ParsedReport(CoverageFormat.OpenCover, [], [.. files.Values]);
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

    private static FileCoverage FileOf(Dictionary<string, FileCoverage> files, string path) =>
        files.TryGetValue(path, out var file) ? file : files[path] = new FileCoverage(path);
}
