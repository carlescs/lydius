import {
  ArchitectureHealth,
  cycleMembership,
  DISTANCE_FAR,
  DISTANCE_NEAR,
  isCycleEdge,
  isIsolated,
  languageLabel,
  limitsFor,
  moduleHealth,
  nearCoupling,
  typeHealth,
  typeKey,
} from '../../models/architecture-health';
import {
  ArchitectureEdge,
  ArchitectureLevel,
  ArchitectureLimits,
  DependencyCycle,
  ModuleMetrics,
  TypeMetrics,
} from '../../models/architecture.model';

export interface MapRect {
  readonly x: number;
  readonly y: number;
  readonly width: number;
  readonly height: number;
}

export interface MapNode {
  /** Unique id (`moduleName`, `Namespace::Type`, or `container:<lang>:<path>`). */
  readonly id: string;
  readonly kind: 'container' | 'leaf';
  readonly label: string;
  readonly fullName: string;
  readonly sublabel: string;
  readonly language: string;
  readonly depth: number;
  readonly rect: MapRect;
  readonly column: number;
  readonly health: ArchitectureHealth;
  readonly healthReason?: string;
  readonly cycle?: number;
  readonly isolated: boolean;
  readonly ca: number;
  readonly ce: number;
  readonly instability: number;
  readonly filePath?: string;
  readonly line?: number;
  readonly extraLabel?: string;
  readonly extraValue?: string;
  readonly childCount: number;
  readonly parentId?: string;
  /** Leaf ids contained inside this node (for containers, all descendant leaves; for leaves, `[id]`). */
  readonly leafIds: readonly string[];
}

export interface MapEdge {
  readonly source: string;
  readonly target: string;
  readonly language: string;
  readonly weight: number;
  readonly inCycle: boolean;
  /** True when target is to the left of (or in the same column as) source. */
  readonly isBackward: boolean;
}

export interface ArchitectureMapLayout {
  readonly nodes: readonly MapNode[];
  readonly nodeById: ReadonlyMap<string, MapNode>;
  readonly containers: readonly MapNode[];
  readonly leaves: readonly MapNode[];
  readonly edges: readonly MapEdge[];
  readonly width: number;
  readonly height: number;
  readonly truncatedCount: number;
}

export interface MapLayoutOptions {
  readonly granularity: ArchitectureLevel;
  readonly modules: readonly ModuleMetrics[];
  readonly types: readonly TypeMetrics[];
  readonly moduleEdges: readonly ArchitectureEdge[];
  readonly typeEdges: readonly ArchitectureEdge[];
  readonly moduleCycles: readonly DependencyCycle[];
  readonly typeCycles: readonly DependencyCycle[];
  readonly limits: readonly ArchitectureLimits[];
  readonly cyclesOnly?: boolean;
  readonly searchQuery?: string;
}

interface TreeBuilderNode {
  readonly id: string;
  readonly kind: 'container' | 'leaf';
  label: string;
  readonly fullName: string;
  readonly language: string;
  readonly children: Map<string, TreeBuilderNode>;
  readonly leaf?: LeafData;
  width: number;
  height: number;
  relX: number;
  relY: number;
  column: number;
  leafIds: string[];
}

interface LeafData {
  readonly id: string;
  readonly label: string;
  readonly fullName: string;
  readonly sublabel: string;
  readonly language: string;
  readonly health: ArchitectureHealth;
  readonly healthReason?: string;
  readonly cycle?: number;
  readonly isolated: boolean;
  readonly ca: number;
  readonly ce: number;
  readonly instability: number;
  readonly filePath?: string;
  readonly line?: number;
  readonly extraLabel?: string;
  readonly extraValue?: string;
}

const MAX_TYPE_LEAVES = 500;
const LEAF_WIDTH = 148;
const LEAF_HEIGHT = 48;
const CONTAINER_HEADER_H = 26;
const CONTAINER_PAD_X = 14;
const CONTAINER_PAD_BOTTOM = 14;
const COL_GAP = 32;
const ROW_GAP = 14;

function moduleHealthReason(m: ModuleMetrics): string | undefined {
  if (isIsolated(m)) return 'No coupling either way, so instability and distance say nothing';
  if (m.distance >= DISTANCE_FAR) return `D ${m.distance.toFixed(2)}: far from the main sequence`;
  if (m.distance >= DISTANCE_NEAR)
    return `D ${m.distance.toFixed(2)}: drifting from the main sequence`;
  return undefined;
}

function typeHealthReason(t: TypeMetrics, limits: ArchitectureLimits): string | undefined {
  const reasons: string[] = [];
  if (t.efferentCoupling > limits.maxCoupling) {
    reasons.push(`Ce ${t.efferentCoupling} is above the maximum of ${limits.maxCoupling}`);
  } else if (t.efferentCoupling >= nearCoupling(limits.maxCoupling)) {
    reasons.push(`Ce ${t.efferentCoupling} is close to the maximum of ${limits.maxCoupling}`);
  }
  if (t.lcom4 > limits.maxLcom4) {
    reasons.push(`LCOM4 ${t.lcom4} is above the maximum of ${limits.maxLcom4}`);
  }
  return reasons.length > 0 ? reasons.join('; ') : undefined;
}

function splitSegments(name: string): string[] {
  const sep = name.includes('/') ? '/' : '.';
  const parts = name.split(sep).filter(Boolean);
  return parts.length > 0 ? parts : [name];
}

function joinSegments(a: string, b: string): string {
  const sep = a.includes('/') || b.includes('/') ? '/' : '.';
  return `${a}${sep}${b}`;
}

/**
 * Compact single-child container chains (e.g. `src` -> `app` -> `features` becomes `src/app/features`)
 * so the hierarchy stays readable without empty nested frames.
 */
function compactTree(node: TreeBuilderNode, isRoot: boolean): TreeBuilderNode {
  const compactedChildren = new Map<string, TreeBuilderNode>();
  for (const [key, child] of node.children) {
    const compacted = compactTree(child, false);
    compactedChildren.set(key, compacted);
  }
  node.children.clear();
  for (const [key, child] of compactedChildren) {
    node.children.set(key, child);
  }

  if (!isRoot && node.kind === 'container' && node.children.size === 1) {
    const [onlyChild] = node.children.values();
    if (onlyChild.kind === 'container') {
      onlyChild.label = joinSegments(node.label, onlyChild.label);
      return onlyChild;
    }
  }
  return node;
}

/**
 * Computes Tarjan's strongly connected components on a small sibling graph and returns
 * a left-to-right column index for each sibling node:
 * - Sinks (no outgoing edges) sit on the rightmost column.
 * - Nodes in column k have at least one dependency on column k+1 (or rightwards).
 * - Nodes in the same column have no dependencies between them (unless in a cycle).
 */
function assignColumns(
  siblingIds: readonly string[],
  outEdges: ReadonlyMap<string, ReadonlySet<string>>,
): Map<string, number> {
  const n = siblingIds.length;
  const result = new Map<string, number>();
  if (n === 0) return result;
  if (n === 1) {
    result.set(siblingIds[0], 0);
    return result;
  }

  // Tarjan's SCC
  let index = 0;
  const indices = new Map<string, number>();
  const lowlink = new Map<string, number>();
  const onStack = new Set<string>();
  const stack: string[] = [];
  const sccs: string[][] = [];
  const sccOf = new Map<string, number>();

  const strongConnect = (v: string) => {
    indices.set(v, index);
    lowlink.set(v, index);
    index++;
    stack.push(v);
    onStack.add(v);

    for (const w of outEdges.get(v) ?? []) {
      if (!indices.has(w)) {
        strongConnect(w);
        lowlink.set(v, Math.min(lowlink.get(v)!, lowlink.get(w)!));
      } else if (onStack.has(w)) {
        lowlink.set(v, Math.min(lowlink.get(v)!, indices.get(w)!));
      }
    }

    if (lowlink.get(v) === indices.get(v)) {
      const sccIdx = sccs.length;
      const component: string[] = [];
      while (true) {
        const w = stack.pop()!;
        onStack.delete(w);
        sccOf.set(w, sccIdx);
        component.push(w);
        if (w === v) break;
      }
      sccs.push(component);
    }
  };

  for (const id of siblingIds) {
    if (!indices.has(id)) strongConnect(id);
  }

  // Condensed DAG of SCCs: compute longest path from each SCC to any sink.
  const sccCount = sccs.length;
  const sccOut = Array.from({ length: sccCount }, () => new Set<number>());
  for (const u of siblingIds) {
    const su = sccOf.get(u)!;
    for (const v of outEdges.get(u) ?? []) {
      const sv = sccOf.get(v)!;
      if (su !== sv) sccOut[su].add(sv);
    }
  }

  const depthFromRight = new Array<number>(sccCount).fill(0);
  const memo = new Array<boolean>(sccCount).fill(false);

  const computeDepth = (s: number): number => {
    if (memo[s]) return depthFromRight[s];
    memo[s] = true;
    let maxChild = -1;
    for (const target of sccOut[s]) {
      maxChild = Math.max(maxChild, computeDepth(target));
    }
    depthFromRight[s] = maxChild + 1;
    return depthFromRight[s];
  };

  let maxDepth = 0;
  for (let s = 0; s < sccCount; s++) {
    maxDepth = Math.max(maxDepth, computeDepth(s));
  }

  for (const id of siblingIds) {
    const s = sccOf.get(id)!;
    result.set(id, maxDepth - depthFromRight[s]);
  }

  return result;
}

type CycleOf = (language: string, id: string) => number | undefined;

function moduleLeaf(m: ModuleMetrics, cycle: number | undefined): LeafData {
  return {
    id: m.name,
    label: splitSegments(m.name).pop() ?? m.name,
    fullName: m.name,
    sublabel: `${languageLabel(m.language)} · ${m.typeCount} types`,
    language: m.language,
    health: moduleHealth(m),
    healthReason: moduleHealthReason(m),
    cycle,
    isolated: isIsolated(m),
    ca: m.afferentCoupling,
    ce: m.efferentCoupling,
    instability: m.instability,
    extraLabel: 'Abstractness / Distance',
    extraValue: `A=${m.abstractness.toFixed(2)} · D=${m.distance.toFixed(2)}`,
  };
}

function typeLeaf(t: TypeMetrics, limits: ArchitectureLimits, cycle: number | undefined): LeafData {
  const id = typeKey(t);
  return {
    id,
    label: t.name,
    fullName: id,
    sublabel: t.namespace,
    language: t.language,
    health: typeHealth(t, limits),
    healthReason: typeHealthReason(t, limits),
    cycle,
    isolated: t.afferentCoupling + t.efferentCoupling === 0,
    ca: t.afferentCoupling,
    ce: t.efferentCoupling,
    instability: t.instability,
    filePath: t.filePath,
    line: t.line,
    extraLabel: 'Kind / Cohesion',
    extraValue: `${t.kind} · LCOM4=${t.lcom4}`,
  };
}

/** The modules or types on the map; of the types, the most coupled ones when there are too many. */
function buildLeaves(
  options: MapLayoutOptions,
  cycleOf: CycleOf,
): { readonly leaves: readonly LeafData[]; readonly truncatedCount: number } {
  const { granularity, modules, types, limits, cyclesOnly = false } = options;
  if (granularity === 'modules') {
    const leaves = modules.map((m) => moduleLeaf(m, cycleOf(m.language, m.name)));
    return {
      leaves: cyclesOnly ? leaves.filter((l) => l.cycle !== undefined) : leaves,
      truncatedCount: 0,
    };
  }

  const inCycle = (t: TypeMetrics) => cycleOf(t.language, typeKey(t)) !== undefined;
  const shown = cyclesOnly ? types.filter(inCycle) : types;
  const coupling = (t: TypeMetrics) => t.efferentCoupling + t.afferentCoupling;
  const kept =
    shown.length > MAX_TYPE_LEAVES
      ? [...shown].sort((a, b) => coupling(b) - coupling(a)).slice(0, MAX_TYPE_LEAVES)
      : shown;
  return {
    leaves: kept.map((t) =>
      typeLeaf(t, limitsFor(limits, t.language), cycleOf(t.language, typeKey(t))),
    ),
    truncatedCount: shown.length - kept.length,
  };
}

/** The dependencies of each leaf on the others. */
function leafDependencies(
  leaves: readonly LeafData[],
  edges: readonly ArchitectureEdge[],
): ReadonlyMap<string, ReadonlySet<string>> {
  const leafOut = new Map(leaves.map((l) => [l.id, new Set<string>()]));
  for (const e of edges) {
    if (e.source !== e.target) {
      leafOut.get(e.source)?.add(e.target);
    }
  }
  return leafOut;
}

/** The size and place of a node before the layout gives it one. */
const UNPLACED = { width: 0, height: 0, relX: 0, relY: 0, column: 0 };

/** The container at the end of a path of segments below `root`, with those on the way, created when missing. */
function containerAt(
  root: TreeBuilderNode,
  segments: readonly string[],
  language: string,
  rootPath: string,
): TreeBuilderNode {
  let current = root;
  let path = rootPath;
  for (const segment of segments) {
    path = path ? `${path}/${segment}` : segment;
    const child: TreeBuilderNode = current.children.get(segment) ?? {
      ...UNPLACED,
      id: `container:${language}:${path}`,
      kind: 'container',
      label: segment,
      fullName: path,
      language,
      children: new Map(),
      leafIds: [],
    };
    current.children.set(segment, child);
    current = child;
  }
  return current;
}

/** Groups the leaves by namespace or directory, below their language when there are several. */
function buildHierarchy(
  leaves: readonly LeafData[],
  granularity: ArchitectureLevel,
): TreeBuilderNode {
  const languages = new Set(leaves.map((l) => l.language));
  const multiLanguage = languages.size > 1;
  const root: TreeBuilderNode = {
    ...UNPLACED,
    id: '__root__',
    kind: 'container',
    label: 'Architecture',
    fullName: '',
    language: leaves[0]?.language ?? '',
    children: new Map(),
    leafIds: [],
  };

  for (const leaf of leaves) {
    const path =
      granularity === 'modules'
        ? splitSegments(leaf.fullName).slice(0, -1)
        : splitSegments(leaf.sublabel);
    const container = multiLanguage
      ? containerAt(root, [languageLabel(leaf.language), ...path], leaf.language, leaf.language)
      : containerAt(root, path, leaf.language, '');
    container.children.set(`leaf:${leaf.id}`, {
      ...UNPLACED,
      id: leaf.id,
      kind: 'leaf',
      label: leaf.label,
      fullName: leaf.fullName,
      language: leaf.language,
      children: new Map(),
      leaf,
      width: LEAF_WIDTH,
      height: LEAF_HEIGHT,
      leafIds: [leaf.id],
    });
  }

  return root;
}

/** Fills in the ids of the leaves below each node, bottom-up. */
function collectLeaves(node: TreeBuilderNode): string[] {
  if (node.kind === 'leaf') {
    node.leafIds = [node.id];
    return node.leafIds;
  }
  const ids: string[] = [];
  for (const child of node.children.values()) {
    ids.push(...collectLeaves(child));
  }
  node.leafIds = ids;
  return ids;
}

/** The dependencies between the children of a container that its leaves add up to. */
function siblingDependencies(
  children: readonly TreeBuilderNode[],
  leafOut: ReadonlyMap<string, ReadonlySet<string>>,
): ReadonlyMap<string, ReadonlySet<string>> {
  const leafToChild = new Map(
    children.flatMap((child) => child.leafIds.map((lid): [string, string] => [lid, child.id])),
  );
  const siblingOut = new Map<string, Set<string>>();
  for (const child of children) {
    const targets = child.leafIds
      .flatMap((lid) => [...(leafOut.get(lid) ?? [])])
      .map((target) => leafToChild.get(target))
      .filter((target) => target !== undefined && target !== child.id);
    siblingOut.set(child.id, new Set(targets as string[]));
  }
  return siblingOut;
}

/** The children by column, left to right; within each, containers first and then alphabetically. */
function groupInColumns(
  children: readonly TreeBuilderNode[],
  colOf: ReadonlyMap<string, number>,
): readonly TreeBuilderNode[][] {
  const columns = new Map<number, TreeBuilderNode[]>();
  for (const child of children) {
    child.column = colOf.get(child.id) ?? 0;
    const list = columns.get(child.column) ?? [];
    list.push(child);
    columns.set(child.column, list);
  }
  return [...columns.keys()]
    .sort((a, b) => a - b)
    .map((column) =>
      columns.get(column)!.sort((a, b) => {
        if (a.kind !== b.kind) return a.kind === 'container' ? -1 : 1;
        return a.label.localeCompare(b.label);
      }),
    );
}

/** Lays out a container bottom-up, its children in columns from left to right. */
function layoutContainer(
  node: TreeBuilderNode,
  leafOut: ReadonlyMap<string, ReadonlySet<string>>,
  isRoot: boolean,
): void {
  if (node.kind === 'leaf') return;

  const children = [...node.children.values()];
  for (const child of children) {
    layoutContainer(child, leafOut, false);
  }

  if (children.length === 0) {
    node.width = LEAF_WIDTH;
    node.height = LEAF_HEIGHT;
    return;
  }

  const colOf = assignColumns(
    children.map((c) => c.id),
    siblingDependencies(children, leafOut),
  );
  const padX = isRoot ? 20 : CONTAINER_PAD_X;
  const padTop = isRoot ? 20 : CONTAINER_HEADER_H + 10;
  const padBottom = isRoot ? 20 : CONTAINER_PAD_BOTTOM;

  let curX = padX;
  let maxColHeight = 0;

  for (const list of groupInColumns(children, colOf)) {
    const colWidth = Math.max(...list.map((c) => c.width));
    let curY = padTop;

    for (const child of list) {
      child.relX = curX + (colWidth - child.width) / 2;
      child.relY = curY;
      curY += child.height + ROW_GAP;
    }

    maxColHeight = Math.max(maxColHeight, curY - ROW_GAP - padTop);
    curX += colWidth + COL_GAP;
  }

  const innerWidth = curX - COL_GAP - padX;
  const headerMinWidth = isRoot ? 0 : Math.min(260, node.label.length * 7.5 + 48);
  node.width = Math.max(innerWidth + padX * 2, headerMinWidth);
  node.height = maxColHeight + padTop + padBottom;
}

/** Where a node ends up on the map. */
interface Placement {
  readonly x: number;
  readonly y: number;
  readonly depth: number;
  readonly parentId?: string;
}

function leafMapNode(
  node: TreeBuilderNode,
  l: LeafData,
  { x, y, depth, parentId }: Placement,
): MapNode {
  return {
    id: l.id,
    kind: 'leaf',
    label: l.label,
    fullName: l.fullName,
    sublabel: l.sublabel,
    language: l.language,
    depth,
    rect: { x, y, width: node.width, height: node.height },
    column: node.column,
    health: l.health,
    healthReason: l.healthReason,
    cycle: l.cycle,
    isolated: l.isolated,
    ca: l.ca,
    ce: l.ce,
    instability: l.instability,
    filePath: l.filePath,
    line: l.line,
    extraLabel: l.extraLabel,
    extraValue: l.extraValue,
    childCount: 0,
    parentId,
    leafIds: [l.id],
  };
}

function worstHealth(leaves: readonly LeafData[]): ArchitectureHealth {
  if (leaves.some((l) => l.health === 'over')) return 'over';
  return leaves.some((l) => l.health === 'near') ? 'near' : 'within';
}

function containerMapNode(
  node: TreeBuilderNode,
  leaves: readonly LeafData[],
  granularity: ArchitectureLevel,
  { x, y, depth, parentId }: Placement,
): MapNode {
  const cycles = new Set(leaves.map((l) => l.cycle).filter((c) => c !== undefined));
  const totalCa = leaves.reduce((s, l) => s + l.ca, 0);
  const totalCe = leaves.reduce((s, l) => s + l.ce, 0);
  const contents = `${leaves.length} ${granularity === 'modules' ? 'modules' : 'types'}`;
  return {
    id: node.id,
    kind: 'container',
    label: node.label,
    fullName: node.fullName,
    sublabel: `${languageLabel(node.language)} · ${contents}`,
    language: node.language,
    depth,
    rect: { x, y, width: node.width, height: node.height },
    column: node.column,
    health: worstHealth(leaves),
    cycle: cycles.size === 1 ? [...cycles][0] : undefined,
    isolated: leaves.every((l) => l.isolated),
    ca: totalCa,
    ce: totalCe,
    instability: totalCa + totalCe > 0 ? totalCe / (totalCa + totalCe) : 0,
    extraLabel: 'Contains',
    extraValue: contents,
    childCount: node.children.size,
    parentId,
    leafIds: node.leafIds,
  };
}

/**
 * Builds a SonarQube-inspired hierarchical, left-to-right layered architecture map:
 * - Recursively groups modules or types inside their namespace/directory containers.
 * - Within every container, orders children into columns from left (orchestrators/entry points)
 *   to right (foundational utilities with no outgoing dependencies).
 * - Preserves dependency cycles and project limit health colours (ADR 0071).
 */
export function buildArchitectureMapLayout(options: MapLayoutOptions): ArchitectureMapLayout {
  const { granularity, moduleEdges, typeEdges, moduleCycles, typeCycles } = options;

  const membership = cycleMembership(granularity === 'modules' ? moduleCycles : typeCycles);
  const { leaves, truncatedCount } = buildLeaves(options, (language, id) =>
    membership.get(`${language}:${id}`),
  );

  if (leaves.length === 0) {
    return {
      nodes: [],
      nodeById: new Map(),
      containers: [],
      leaves: [],
      edges: [],
      width: 0,
      height: 0,
      truncatedCount,
    };
  }

  const leafSet = new Set(leaves.map((l) => l.id));
  const rawEdges = granularity === 'modules' ? moduleEdges : typeEdges;
  const validEdges = rawEdges.filter((e) => leafSet.has(e.source) && leafSet.has(e.target));

  const root = buildHierarchy(leaves, granularity);
  compactTree(root, true);
  collectLeaves(root);
  layoutContainer(root, leafDependencies(leaves, validEdges), true);

  // Assign absolute coordinates top-down and materialize MapNodes
  const nodes: MapNode[] = [];
  const leafById = new Map(leaves.map((l) => [l.id, l]));

  const materialize = (node: TreeBuilderNode, place: Placement): void => {
    nodes.push(
      node.leaf
        ? leafMapNode(node, node.leaf, place)
        : containerMapNode(
            node,
            node.leafIds.map((id) => leafById.get(id)!),
            granularity,
            place,
          ),
    );
    materializeChildren(node, place, place.depth + 1, node.id);
  };
  const materializeChildren = (
    node: TreeBuilderNode,
    { x, y }: Placement,
    depth: number,
    parentId?: string,
  ): void => {
    for (const child of node.children.values()) {
      materialize(child, { x: x + child.relX, y: y + child.relY, depth, parentId });
    }
  };
  // The root itself is not drawn.
  materializeChildren(root, { x: 0, y: 0, depth: 0 }, 0);

  const nodeById = new Map(nodes.map((n) => [n.id, n]));
  const edges: MapEdge[] = validEdges
    .filter((e) => e.source !== e.target && nodeById.has(e.source) && nodeById.has(e.target))
    .map((e) => {
      const s = nodeById.get(e.source)!;
      const t = nodeById.get(e.target)!;
      const sCenter = s.rect.x + s.rect.width / 2;
      const tCenter = t.rect.x + t.rect.width / 2;
      return {
        source: e.source,
        target: e.target,
        language: e.language,
        weight: e.weight,
        inCycle: isCycleEdge(e, membership),
        isBackward: tCenter <= sCenter,
      };
    });

  return {
    nodes,
    nodeById,
    containers: nodes.filter((n) => n.kind === 'container'),
    leaves: nodes.filter((n) => n.kind === 'leaf'),
    edges,
    width: root.width,
    height: root.height,
    truncatedCount,
  };
}
