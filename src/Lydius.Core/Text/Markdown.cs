using System.Text;
using Lydius.Core.Findings;

namespace Lydius.Core.Text;

/// <summary>
/// Text from the scanned repository (messages, rule IDs, paths) in Markdown for pull and merge request
/// comments: it must not render as links, images, HTML or @-mentions, nor break a table.
/// </summary>
public static class Markdown
{
    /// <summary>Plain text in Markdown: no formatting, links, HTML, table breaks or @-mentions.</summary>
    public static string Escape(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var sb = new StringBuilder(text.Length + 16);
        foreach (var c in text)
        {
            switch (c)
            {
                case '\r' or '\n' or '\t':
                    sb.Append(' ');
                    break;
                case '<':
                    sb.Append("&lt;");
                    break;
                case '>':
                    sb.Append("&gt;");
                    break;
                case '&':
                    sb.Append("&amp;");
                    break;
                case '@':
                    sb.Append("@​"); // breaks @-mentions and team mentions
                    break;
                case '\\' or '`' or '*' or '_' or '[' or ']' or '!' or '|' or '#' or '~':
                    sb.Append('\\').Append(c);
                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }

        return sb.ToString();
    }

    /// <summary>A code span for identifiers and paths: backticks and line breaks can't end it early.</summary>
    public static string Code(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return "`" + text.Replace('`', '\'').Replace('\n', ' ').Replace('\r', ' ').Replace("|", "\\|", StringComparison.Ordinal) + "`";
    }

    /// <summary>A link to a URL the CLI or server chose (rule documentation, the dashboard): parentheses can't end it early.</summary>
    public static string Link(string text, Uri url)
    {
        ArgumentNullException.ThrowIfNull(url);
        var target = url.AbsoluteUri.Replace("(", "%28", StringComparison.Ordinal).Replace(")", "%29", StringComparison.Ordinal);
        return $"[{Escape(text)}]({target})";
    }

    /// <summary>A colored circle for a severity, most severe red.</summary>
    public static string Icon(Severity severity) => severity switch
    {
        Severity.Critical => "🔴",
        Severity.High => "🟠",
        Severity.Medium => "🟡",
        Severity.Low => "🔵",
        _ => "⚪",
    };
}
