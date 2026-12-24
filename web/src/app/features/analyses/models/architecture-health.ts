import {
  ArchitectureEdge,
  ArchitectureLimits,
  DependencyCycle,
  ModuleMetrics,
  TypeMetrics,
} from './architecture.model';

/**
 * How a module or type stands against its limits (ADR 0071). Every architecture chart and table colours by this, with
 * the same three tokens (`--color-chart-within`, `-near`, `-over`), so a colour means one thing on the whole tab.
 */
export type ArchitectureHealth = 'within' | 'near' | 'over';

export const HEALTH_COLORS: Readonly<Record<ArchitectureHealth, string>> = {
  within: 'var(--color-chart-within)',
  near: 'var(--color-chart-near)',
  over: 'var(--color-chart-over)',
};

/** Coupling above this share of the maximum is "near" it. */
export const NEAR_SHARE = 0.75;
/** Distance from the main sequence (`|A + I - 1|`) from which a module is drifting, and far from it. */
export const DISTANCE_NEAR = 0.35;
export const DISTANCE_FAR = 0.6;

/** The rules' defaults, for languages the server sent no limits for. */
const DEFAULT_LIMITS = { maxCoupling: 25, maxLcom4: 1 };

export const LANGUAGE_LABELS: Readonly<Record<string, string>> = {
  csharp: 'C#',
  typescript: 'TypeScript / JS',
};

/** Categorical colours of the languages (the main sequence colours modules by language). */
export const LANGUAGE_COLORS: Readonly<Record<string, string>> = {
  csharp: 'var(--color-chart-csharp)',
  typescript: 'var(--color-chart-typescript)',
};

export function languageLabel(language: string): string {
  return LANGUAGE_LABELS[language] ?? language;
}

export function languageColor(language: string): string {
  return LANGUAGE_COLORS[language] ?? 'var(--color-fg-muted)';
}

export function limitsFor(
  limits: readonly ArchitectureLimits[],
  language: string,
): ArchitectureLimits {
  return limits.find((l) => l.language === language) ?? { language, ...DEFAULT_LIMITS };
}

/** The lowest coupling that counts as near the maximum. */
export function nearCoupling(maxCoupling: number): number {
  return Math.floor(maxCoupling * NEAR_SHARE) + 1;
}

/** Over when coupling or LCOM4 is above the project's maximum, near when coupling is close to it. */
export function typeHealth(t: TypeMetrics, limits: ArchitectureLimits): ArchitectureHealth {
  if (t.efferentCoupling > limits.maxCoupling || t.lcom4 > limits.maxLcom4) return 'over';
  return t.efferentCoupling >= nearCoupling(limits.maxCoupling) ? 'near' : 'within';
}

/** Only coupling, against the `high-coupling` maximum. */
export function couplingHealth(t: TypeMetrics, limits: ArchitectureLimits): ArchitectureHealth {
  if (t.efferentCoupling > limits.maxCoupling) return 'over';
  return t.efferentCoupling >= nearCoupling(limits.maxCoupling) ? 'near' : 'within';
}

/** Only cohesion, against the `low-cohesion` maximum. */
export function cohesionHealth(t: TypeMetrics, limits: ArchitectureLimits): ArchitectureHealth {
  return t.lcom4 > limits.maxLcom4 ? 'over' : 'within';
}

/** A module with no coupling either way: its instability means nothing, so neither does its distance. */
export function isIsolated(m: ModuleMetrics): boolean {
  return m.afferentCoupling + m.efferentCoupling === 0;
}

/** By distance from the main sequence; isolated modules are left alone. */
export function moduleHealth(m: ModuleMetrics): ArchitectureHealth {
  if (isIsolated(m)) return 'within';
  if (m.distance >= DISTANCE_FAR) return 'over';
  return m.distance >= DISTANCE_NEAR ? 'near' : 'within';
}

/** Worst first: by distance from the main sequence, then by coupling. Isolated modules, whose distance means nothing, last. */
export function modulesByHealth(modules: readonly ModuleMetrics[]): ModuleMetrics[] {
  const distance = (m: ModuleMetrics) => (isIsolated(m) ? -1 : m.distance);
  const coupling = (m: ModuleMetrics) => m.afferentCoupling + m.efferentCoupling;
  return [...modules].sort(
    (a, b) =>
      distance(b) - distance(a) || coupling(b) - coupling(a) || a.name.localeCompare(b.name),
  );
}

/** The last `keep` parts of a module name, with its own separator (`.` for namespaces, `/` for directories). */
export function shortModuleName(name: string, keep: number): string {
  const separator = name.includes('/') ? '/' : '.';
  const parts = name.split(separator).filter(Boolean);
  return parts.length > keep ? `…${parts.slice(-keep).join(separator)}` : name;
}

export function typeKey(t: Pick<TypeMetrics, 'namespace' | 'name'>): string {
  return `${t.namespace}::${t.name}`;
}

/** Which cycle (numbered from 1, largest first) each module or type is in, keyed by `language:id`. */
export function cycleMembership(cycles: readonly DependencyCycle[]): Map<string, number> {
  const membership = new Map<string, number>();
  cycles.forEach((cycle, i) => {
    for (const member of cycle.members) membership.set(`${cycle.language}:${member}`, i + 1);
  });
  return membership;
}

/** Whether an edge closes a cycle: both ends in the same one. */
export function isCycleEdge(
  edge: ArchitectureEdge,
  membership: ReadonlyMap<string, number>,
): boolean {
  const source = membership.get(`${edge.language}:${edge.source}`);
  return source !== undefined && source === membership.get(`${edge.language}:${edge.target}`);
}
