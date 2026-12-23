using System.Text;

namespace Lydius.Coverage.Parsers;

/// <summary>Tells the format of a report from its first bytes, whatever the file is called.</summary>
internal static class CoverageFormatDetector
{
    private const int PeekBytes = 4096;

    /// <summary>The report's format, or null when it is none Lydius reads.</summary>
    public static CoverageFormat? Detect(Stream stream)
    {
        var buffer = new byte[PeekBytes];
        var read = stream.ReadAtLeast(buffer, PeekBytes, throwOnEndOfStream: false);
        stream.Position = 0;
        return Detect(Encoding.UTF8.GetString(buffer, 0, read));
    }

    internal static CoverageFormat? Detect(string head)
    {
        var text = head.TrimStart('\ufeff', ' ', '\t', '\r', '\n');
        if (text.StartsWith('<'))
        {
            var root = RootElement(text);
            return root switch
            {
                "coverage" => CoverageFormat.Cobertura, // Clover's root is also <coverage>: the parser tells them apart
                "CoverageSession" => CoverageFormat.OpenCover,
                _ => null,
            };
        }

        foreach (var line in text.AsSpan().EnumerateLines())
        {
            var trimmed = line.Trim();
            if (trimmed.IsEmpty)
            {
                continue;
            }

            return trimmed.StartsWith("TN:") || trimmed.StartsWith("SF:") ? CoverageFormat.Lcov : null;
        }

        return null;
    }

    /// <summary>The name of the first element that is not a declaration, comment or DOCTYPE.</summary>
    private static string? RootElement(string text)
    {
        var i = 0;
        while ((i = text.IndexOf('<', i)) >= 0 && i + 1 < text.Length)
        {
            var next = text[i + 1];
            if (next is '?' or '!')
            {
                i++;
                continue;
            }

            var end = i + 1;
            while (end < text.Length && !char.IsWhiteSpace(text[end]) && text[end] is not ('>' or '/'))
            {
                end++;
            }

            var name = text[(i + 1)..end];
            var colon = name.IndexOf(':', StringComparison.Ordinal);
            return colon >= 0 ? name[(colon + 1)..] : name;
        }

        return null;
    }
}
