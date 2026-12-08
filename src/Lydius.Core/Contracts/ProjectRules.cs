using Lydius.Core.Rules;

namespace Lydius.Core.Contracts;

/// <summary>
/// Response of <c>GET /api/project/rules</c>: the rules the token's project turned off (catalog ids, see <see cref="RuleCatalog"/>)
/// and the values it set for rule parameters; parameters it did not set take their defaults (ADR 0040).
/// </summary>
public sealed record ProjectRulesResponse(
    IReadOnlyList<string> DisabledRules,
    RuleSettings? RuleSettings = null);
