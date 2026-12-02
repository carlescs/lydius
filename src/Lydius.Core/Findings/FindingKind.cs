namespace Lydius.Core.Findings;

/// <summary>The family of analyzer that produced a finding.</summary>
public enum FindingKind
{
    Sast,
    Sca,
    Secret,
}
