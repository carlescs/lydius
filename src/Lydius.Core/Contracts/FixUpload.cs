using Lydius.Core.Findings;

namespace Lydius.Core.Contracts;

/// <summary>
/// A finding of the baseline that the uploaded analysis no longer reports (it was fixed), with the code it pointed
/// at, as the baseline's scan uploaded it. Sent back in <see cref="AnalysisUploadResponse.FixedCode"/> so the CLI can
/// find where that code is now and upload it with <see cref="FixesUploadRequest"/> (ADR 0040). Secrets
/// (<see cref="FindingKind.Secret"/>) are never sent: the code that replaced a secret stays in the build.
/// </summary>
/// <param name="FindingId">The baseline's finding.</param>
/// <param name="RuleId">The finding's rule: the CLI masks every string literal of a hard-coded credential's fix.</param>
/// <param name="FilePath">The file the finding was in, relative to the repository root.</param>
/// <param name="Line">The finding's first line in the baseline.</param>
/// <param name="EndLine">The finding's last line in the baseline, when it spanned several.</param>
/// <param name="Snippet">The code around the finding in the baseline, secrets masked.</param>
public sealed record FixedFindingCode(long FindingId, string RuleId, string FilePath, int? Line, int? EndLine, CodeSnippet Snippet)
{
    /// <summary>Most fixed findings whose code the server sends back for one upload.</summary>
    public const int MaxFixes = 200;
}

/// <summary>Body of <c>POST /api/analyses/{id}/fixes</c>: the code that fixed the baseline's findings (ADR 0040).</summary>
public sealed record FixesUploadRequest(IReadOnlyList<UploadedFix> Fixes);

/// <summary>Where the code of a fixed finding is now.</summary>
/// <param name="FindingId">The baseline's finding, from <see cref="FixedFindingCode.FindingId"/>.</param>
/// <param name="Snippet">The lines that now stand where the finding's code was, secrets masked; null when the file is gone.</param>
/// <param name="FileRemoved">The finding's file no longer exists: deleting it was the fix.</param>
public sealed record UploadedFix(long FindingId, CodeSnippet? Snippet, bool FileRemoved = false);

/// <summary>Response of <c>POST /api/analyses/{id}/fixes</c>.</summary>
/// <param name="Stored">How many fixes were stored.</param>
public sealed record FixesUploadResponse(int Stored);
