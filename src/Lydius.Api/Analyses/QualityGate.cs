using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Api.Analyses;

/// <summary>The MVP gate: "no new critical or high issues".</summary>
internal static class QualityGate
{
    public const Severity FailAt = Severity.High;

    /// <param name="hasBaseline">False on the first analysis of a project: everything found is the baseline.</param>
    /// <param name="newFailing">Number of new issues at or above <see cref="FailAt"/>, excluding ones triaged as false positive or won't fix.</param>
    public static (GateStatus Status, string Reason) Evaluate(bool hasBaseline, int newFailing)
    {
        if (!hasBaseline)
        {
            return (GateStatus.Passed, "First analysis: baseline established, no issues are new.");
        }

        return newFailing > 0
            ? (GateStatus.Failed, $"{newFailing} new critical or high issue(s).")
            : (GateStatus.Passed, "No new critical or high issues.");
    }
}
