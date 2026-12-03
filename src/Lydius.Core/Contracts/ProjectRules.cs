namespace Lydius.Core.Contracts;

/// <summary>Response of <c>GET /api/project/rules</c>: the rules the token's project turned off (catalog ids, see <c>RuleCatalog</c>).</summary>
public sealed record ProjectRulesResponse(IReadOnlyList<string> DisabledRules);
