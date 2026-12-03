using Lydius.Core.Dependencies;

namespace Lydius.Analyzers.Sca.Lockfiles;

/// <summary>A lockfile's packages, and who depends on whom.</summary>
public sealed record ParsedLockfile(IReadOnlyList<Dependency> Dependencies, DependencyGraph Graph);
