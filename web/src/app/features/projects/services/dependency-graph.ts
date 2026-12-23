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

// Shared collators: `localeCompare` with options builds a new collator on every call, which
// dominates sorting thousands of packages.
const nameCollator = new Intl.Collator(undefined, { sensitivity: 'base' });
const versionCollator = new Intl.Collator(undefined, { numeric: true });

const byName = (a: DependencyItem, b: DependencyItem) =>
  nameCollator.compare(a.name, b.name) || versionCollator.compare(a.version, b.version);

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
    for (const c of children.get(id) ?? []) stack.push(c);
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
export function leadingTo(
  graph: DependencyGraph,
  matching: ReadonlySet<number>,
  parents: ReadonlyMap<number, readonly number[]> = parentsOf(graph),
): Set<number> {
  return walkUp(graph, [...matching], parents);
}

/**
 * For each dependency with advisories somewhere below it in the tree (not counting its own), the
 * most severe of them: the tree flags the packages a vulnerable one is pulled in through.
 */
export function worstBelow(
  graph: DependencyGraph,
  parents: ReadonlyMap<number, readonly number[]> = parentsOf(graph),
): Map<number, Severity> {
  const result = new Map<number, Severity>();
  const items = [...graph.byId.values()];
  for (const severity of SEVERITIES) {
    const start: number[] = [];
    for (const d of items) {
      if (d.advisories.some((a) => a.severity === severity)) {
        for (const p of parents.get(d.id) ?? []) start.push(p);
      }
    }
    // Packages already flagged with a worse severity, and everything above them, are done.
    for (const id of walkUp(graph, start, parents, result)) {
      result.set(id, severity);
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

/** `start` and everything that leads to it, not entering the ids in `skip`. */
function walkUp(
  graph: DependencyGraph,
  start: readonly number[],
  parents: ReadonlyMap<number, readonly number[]> = parentsOf(graph),
  skip?: ReadonlyMap<number, unknown>,
): Set<number> {
  const result = new Set<number>();
  const stack = [...start];
  while (stack.length > 0) {
    const id = stack.pop()!;
    if (result.has(id) || skip?.has(id)) continue;
    result.add(id);
    for (const p of parents.get(id) ?? []) stack.push(p);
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

/** A package node in the interactive dependency diagram. */
export interface DiagramNode {
  readonly id: number;
  readonly item: DependencyItem;
  readonly isMatch: boolean;
  readonly worstAdvisory: Severity | undefined;
  readonly worstBelow: Severity | undefined;
  readonly childIds: readonly number[];
  readonly parentIds: readonly number[];
  readonly degree: number;
  readonly radius: number;
}

/** A directed dependency edge (`sourceId` depends on `targetId`). */
export interface DiagramLink {
  readonly id: string;
  readonly sourceId: number;
  readonly targetId: number;
}

/** Filtered nodes and directed links for the force-directed dependency diagram. */
export interface DiagramData {
  readonly nodes: readonly DiagramNode[];
  readonly links: readonly DiagramLink[];
  readonly byId: ReadonlyMap<number, DiagramNode>;
}

/** Builds the node/link subgraph to show for `items` under `filter`. */
export function buildDiagramData(
  items: readonly DependencyItem[],
  filter: DependencyFilter,
): DiagramData {
  const graph = buildGraph(items);
  const parents = parentsOf(graph);
  const below = worstBelow(graph, parents);

  let matchingIds: Set<number>;
  let shownIds: Set<number>;

  if (!isFiltering(filter)) {
    matchingIds = new Set(graph.byId.keys());
    shownIds = matchingIds;
  } else {
    matchingIds = new Set(
      [...graph.byId.values()].filter((d) => matches(d, filter)).map((d) => d.id),
    );
    shownIds = leadingTo(graph, matchingIds, parents);
    if (filter.query?.trim() && !filter.vulnerableOnly) {
      for (const id of reachable([...matchingIds], graph.children)) {
        shownIds.add(id);
      }
    }
  }

  const orderedItems = [...shownIds]
    .map((id) => graph.byId.get(id)!)
    .sort(
      (a, b) =>
        ECOSYSTEMS.indexOf(a.ecosystem) - ECOSYSTEMS.indexOf(b.ecosystem) ||
        a.manifestPath.localeCompare(b.manifestPath) ||
        Number(b.isDirect) - Number(a.isDirect) ||
        byName(a, b),
    );

  // Parents sort by name like children do; rank once instead of comparing names per pair.
  const order = new Map(
    [...shownIds]
      .map((id) => graph.byId.get(id)!)
      .sort(byName)
      .map((d, i) => [d.id, i]),
  );

  const nodes: DiagramNode[] = orderedItems.map((item) => {
    const childIds = (graph.children.get(item.id) ?? []).filter(
      (cid) => shownIds.has(cid) && cid !== item.id,
    );
    const parentIds = (parents.get(item.id) ?? [])
      .filter((pid) => shownIds.has(pid) && pid !== item.id)
      .sort((a, b) => order.get(a)! - order.get(b)!);
    const degree = childIds.length + parentIds.length;
    const radius = item.isDirect
      ? 10 + Math.min(6, Math.sqrt(degree) * 1.6)
      : 6.5 + Math.min(5, Math.sqrt(degree) * 1.4);

    return {
      id: item.id,
      item,
      isMatch: matchingIds.has(item.id),
      worstAdvisory: worstAdvisory(item),
      worstBelow: below.get(item.id),
      childIds,
      parentIds,
      degree,
      radius,
    };
  });

  const links: DiagramLink[] = [];
  for (const node of nodes) {
    for (const targetId of node.childIds) {
      links.push({ id: `${node.id}->${targetId}`, sourceId: node.id, targetId });
    }
  }

  return {
    nodes,
    links,
    byId: new Map(nodes.map((n) => [n.id, n])),
  };
}

/** `ids` and every package they depend on, directly or not. */
function withDependencies(data: DiagramData, ids: ReadonlySet<number>): ReadonlySet<number> {
  const reached = new Set(ids);
  const stack = [...ids];
  while (stack.length > 0) {
    for (const childId of data.byId.get(stack.pop()!)?.childIds ?? []) {
      if (!reached.has(childId)) {
        reached.add(childId);
        stack.push(childId);
      }
    }
  }
  return reached;
}

/**
 * Filters `data` to packages whose name matches `query` (case-insensitive) and, when
 * `includeDependencies` is true, all direct and transitive packages they depend on.
 */
export function filterDiagramData(
  data: DiagramData,
  query: string,
  includeDependencies: boolean,
): DiagramData {
  const q = query.trim().toLowerCase();
  if (!q) return data;

  const matchingIds = new Set<number>();
  for (const node of data.nodes) {
    if (node.item.name.toLowerCase().includes(q)) {
      matchingIds.add(node.id);
    }
  }

  const shownIds = includeDependencies ? withDependencies(data, matchingIds) : matchingIds;

  const nodes: DiagramNode[] = data.nodes
    .filter((n) => shownIds.has(n.id))
    .map((n) => {
      const childIds = n.childIds.filter((id) => shownIds.has(id));
      const parentIds = n.parentIds.filter((id) => shownIds.has(id));
      const degree = childIds.length + parentIds.length;
      const radius = n.item.isDirect
        ? 10 + Math.min(6, Math.sqrt(degree) * 1.6)
        : 6.5 + Math.min(5, Math.sqrt(degree) * 1.4);
      return {
        ...n,
        isMatch: matchingIds.has(n.id),
        childIds,
        parentIds,
        degree,
        radius,
      };
    });

  const links: DiagramLink[] = data.links.filter(
    (l) => shownIds.has(l.sourceId) && shownIds.has(l.targetId),
  );

  return {
    nodes,
    links,
    byId: new Map(nodes.map((n) => [n.id, n])),
  };
}
