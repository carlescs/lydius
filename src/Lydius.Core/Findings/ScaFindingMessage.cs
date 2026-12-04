using Lydius.Core.Dependencies;

namespace Lydius.Core.Findings;

/// <summary>
/// The message of an SCA finding starts with the affected package and its installed versions:
/// <c>lodash 4.17.19, 4.17.20 is affected by GHSA-…</c>. The dashboard reads them back to show which
/// dependencies an advisory affects, so build the message only here.
/// </summary>
public static class ScaFindingMessage
{
    private const string Affected = " is affected by ";

    /// <param name="rest">Everything after "is affected by ": the advisory id, summary and remedy.</param>
    public static string Format(string package, IEnumerable<string> versions, string rest) =>
        $"{package} {string.Join(", ", versions)}{Affected}{rest}";

    /// <returns>The package at each version the message names; empty for any other message.</returns>
    public static IReadOnlyList<PackageRef> AffectedPackages(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        var end = message.IndexOf(Affected, StringComparison.Ordinal);
        var space = end < 0 ? -1 : message.IndexOf(' ', 0, end);
        if (space <= 0)
        {
            return [];
        }

        var name = message[..space];
        return [.. message[(space + 1)..end]
            .Split(", ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(version => new PackageRef(name, version))];
    }
}
