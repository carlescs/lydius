import { Severity, SEVERITIES } from '../../../models/analysis.model';
import {
  DependencyFilter,
  DependencyItem,
  Ecosystem,
  ECOSYSTEMS,
} from '../models/dependency.model';

/** Dependencies of one lockfile, with the packages the tree starts from. */
export interface Lockfile {
  readonly path: string;
  readonly ecosystem: Ecosystem;
  readonly items: readonly DependencyItem[];
  /** Direct dependencies: the top of the tree. */
  readonly direct: readonly DependencyItem[];
  /**
   * Transitive packages no direct one leads to (e.g. brought in by a project reference, or every
   * transitive one when the CLI uploaded no links): where the tree starts for the rest, so every
   * package appears somewhere in it.
   */
  readonly unreached: readonly DependencyItem[];
}

/** The dependencies of an analysis, indexed for the tree. */
export interface DependencyGraph {
  readonly byId: ReadonlyMap<number, DependencyItem>;
  readonly lockfiles: readonly Lockfile[];
  /** Child ids by parent id, children ordered by name. */
  readonly children: ReadonlyMap<number, readonly number[]>;
}

const byName = (a: DependencyItem, b: DependencyItem) =>
  a.name.localeCompare(b.name, undefined, { sensitivity: 'base' }) ||
  a.version.localeCompare(b.version, undefined, { numeric: true });

export function buildGraph(items: readonly DependencyItem[]): DependencyGraph {
  const byId = new Map(items.map((d) => [d.id, d]));
  const children = new Map<number, readonly number[]>();
  for (const d of items) {
    const known = d.dependsOn.map((id) => byId.get(id)).filter((c) => c !== undefined);
    children.set(
      d.id,
      known.sort(byName).map((c) => c.id),
    );
  }

  const groups = new Map<string, DependencyItem[]>();
  for (const d of items) {
    const group = groups.get(d.manifestPath);
    if (group) group.push(d);
    else groups.set(d.manifestPath, [d]);
  }

  const lockfiles = [...groups.entries()]
    .sort(
      ([a, ga], [b, gb]) =>
        ECOSYSTEMS.indexOf(ga[0].ecosystem) - ECOSYSTEMS.indexOf(gb[0].ecosystem) ||
        a.localeCompare(b),
    )
    .map(([path, group]): Lockfile => {
      const direct = group.filter((d) => d.isDirect).sort(byName);
      const reached = reachable(
        direct.map((d) => d.id),
        children,
      );
      const unreached = group.filter((d) => !reached.has(d.id));
      // Of the unreached, start from those no other unreached package leads to, then (for
      // packages only in cycles) from the first of each cycle still left.
      const ledTo = new Set(unreached.flatMap((d) => children.get(d.id) ?? []));
      const extra = unreached.filter((d) => !ledTo.has(d.id));
      const covered = reachable(
        extra.map((d) => d.id),
        children,
      );
      for (const d of [...unreached].sort(byName)) {
        if (covered.has(d.id)) continue;
        extra.push(d);
        for (const id of reachable([d.id], children)) covered.add(id);
      }
      return {
        path,
        ecosystem: group[0].ecosystem,
        items: group,
        direct,
        unreached: extra.sort(byName),
      };
    });

  return { byId, lockfiles, children };
}

/** Ids reachable from `start`, including it. */
function reachable(start: readonly number[], children: ReadonlyMap<number, readonly number[]>) {
  const seen = new Set<number>();
  const stack = [...start];
  while (stack.length > 0) {
    const id = stack.pop()!;
    if (seen.has(id)) continue;
    seen.add(id);
    stack.push(...(children.get(id) ?? []));
  }
  return seen;
}

/** True when the filter narrows the list at all. */
export function isFiltering(filter: DependencyFilter): boolean {
  return !!filter.ecosystem || !!filter.query || !!filter.lockfile || filter.vulnerableOnly;
}

/** Whether a dependency passes the filter. */
export function matches(item: DependencyItem, filter: DependencyFilter): boolean {
  const query = filter.query?.trim().toLowerCase();
  return (
    (!filter.ecosystem || item.ecosystem === filter.ecosystem) &&
    (!query || item.name.toLowerCase().includes(query)) &&
    (!filter.lockfile || item.manifestPath === filter.lockfile) &&
    (!filter.vulnerableOnly || item.advisories.length > 0)
  );
}

/** Ids of the dependencies `matching` holds, and of every dependency that leads to one of them. */
export function leadingTo(graph: DependencyGraph, matching: ReadonlySet<number>): Set<number> {
  return walkUp(graph, [...matching]);
}

/**
 * For each dependency with advisories somewhere below it in the tree (not counting its own), the
 * most severe of them: the tree flags the packages a vulnerable one is pulled in through.
 */
export function worstBelow(graph: DependencyGraph): Map<number, Severity> {
  const parents = parentsOf(graph);
  const result = new Map<number, Severity>();
  for (const severity of SEVERITIES) {
    const vulnerable = [...graph.byId.values()].filter((d) =>
      d.advisories.some((a) => a.severity === severity),
    );
    const above = walkUp(
      graph,
      vulnerable.flatMap((d) => parents.get(d.id) ?? []),
      parents,
    );
    for (const id of above) {
      if (!result.has(id)) result.set(id, severity);
    }
  }
  return result;
}

function parentsOf(graph: DependencyGraph): Map<number, number[]> {
  const parents = new Map<number, number[]>();
  for (const [parent, kids] of graph.children) {
    for (const child of kids) {
      const list = parents.get(child);
      if (list) list.push(parent);
      else parents.set(child, [parent]);
    }
  }
  return parents;
}

/** `start` and everything that leads to it. */
function walkUp(
  graph: DependencyGraph,
  start: readonly number[],
  parents = parentsOf(graph),
): Set<number> {
  const result = new Set<number>();
  const stack = [...start];
  while (stack.length > 0) {
    const id = stack.pop()!;
    if (result.has(id)) continue;
    result.add(id);
    stack.push(...(parents.get(id) ?? []));
  }
  return result;
}

/** The most severe advisory of a dependency, if any (they come most severe first). */
export function worstAdvisory(item: DependencyItem): Severity | undefined {
  return item.advisories[0]?.severity;
}

/** Severity rank for sorting: higher is more severe, 0 for none. */
export function severityRank(severity: Severity | undefined): number {
  return severity ? SEVERITIES.length - SEVERITIES.indexOf(severity) : 0;
}
