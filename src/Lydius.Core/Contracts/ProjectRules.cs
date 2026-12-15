using Lydius.Core.Rules;

namespace Lydius.Core.Contracts;

/// <summary>
/// Response of <c>GET /api/project/rules</c>: the rules that do not run on the token's project (catalog ids, see
/// <see cref="RuleCatalog"/>; worked out from the project's, the server's and the rules' own states, ADR 0069),
/// the values it set for rule parameters (parameters it did not set take their defaults; ADR 0040), and the severities
/// that replace the rules' own: the server-wide overrides with the project's on top (ADR 0048). A server older than
/// the overrides sends none. <see cref="AnalysisExclusions"/> and <see cref="CoverageExclusions"/> are the project's glob
/// patterns of paths left out of the analysis and of coverage (ADR 0060); a server older than them sends none.
/// </summary>
public sealed record ProjectRulesResponse(
    IReadOnlyList<string> DisabledRules,
    RuleSettings? RuleSettings = null,
    SeverityOverrides? SeverityOverrides = null,
    IReadOnlyList<string>? AnalysisExclusions = null,
    IReadOnlyList<string>? CoverageExclusions = null);
