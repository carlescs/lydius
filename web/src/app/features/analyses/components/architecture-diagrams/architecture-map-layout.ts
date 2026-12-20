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

/**
 * Builds a SonarQube-inspired hierarchical, left-to-right layered architecture map:
 * - Recursively groups modules or types inside their namespace/directory containers.
 * - Within every container, orders children into columns from left (orchestrators/entry points)
 *   to right (foundational utilities with no outgoing dependencies).
 * - Preserves dependency cycles and project limit health colours (ADR 0071).
 */
export function buildArchitectureMapLayout(options: MapLayoutOptions): ArchitectureMapLayout {
  const {
    granularity,
    modules,
    types,
    moduleEdges,
    typeEdges,
    moduleCycles,
    typeCycles,
    limits,
    cyclesOnly = false,
  } = options;

  const membership = cycleMembership(granularity === 'modules' ? moduleCycles : typeCycles);
  const cycleOf = (language: string, id: string) => membership.get(`${language}:${id}`);

  const leaves: LeafData[] = [];
  let truncatedCount = 0;

  if (granularity === 'modules') {
    const shown = cyclesOnly ? modules.filter((m) => cycleOf(m.language, m.name)) : modules;
    for (const m of shown) {
      leaves.push({
        id: m.name,
        label: splitSegments(m.name).pop() ?? m.name,
        fullName: m.name,
        sublabel: `${languageLabel(m.language)} · ${m.typeCount} types`,
        language: m.language,
        health: moduleHealth(m),
        healthReason: moduleHealthReason(m),
        cycle: cycleOf(m.language, m.name),
        isolated: isIsolated(m),
        ca: m.afferentCoupling,
        ce: m.efferentCoupling,
        instability: m.instability,
        extraLabel: 'Abstractness / Distance',
        extraValue: `A=${m.abstractness.toFixed(2)} · D=${m.distance.toFixed(2)}`,
      });
    }
  } else {
    const shown = cyclesOnly ? types.filter((t) => cycleOf(t.language, typeKey(t))) : types;
    let sourceTypes = shown;
    if (shown.length > MAX_TYPE_LEAVES) {
      truncatedCount = shown.length - MAX_TYPE_LEAVES;
      sourceTypes = [...shown]
        .sort(
          (a, b) =>
            b.efferentCoupling + b.afferentCoupling - (a.efferentCoupling + a.afferentCoupling),
        )
        .slice(0, MAX_TYPE_LEAVES);
    }
    for (const t of sourceTypes) {
      const id = typeKey(t);
      const typeLimits = limitsFor(limits, t.language);
      leaves.push({
        id,
        label: t.name,
        fullName: id,
        sublabel: t.namespace,
        language: t.language,
        health: typeHealth(t, typeLimits),
        healthReason: typeHealthReason(t, typeLimits),
        cycle: cycleOf(t.language, id),
        isolated: t.afferentCoupling + t.efferentCoupling === 0,
        ca: t.afferentCoupling,
        ce: t.efferentCoupling,
        instability: t.instability,
        filePath: t.filePath,
        line: t.line,
        extraLabel: 'Kind / Cohesion',
        extraValue: `${t.kind} · LCOM4=${t.lcom4}`,
      });
    }
  }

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

  // Build adjacency between leaf ids
  const leafOut = new Map<string, Set<string>>();
  for (const l of leaves) leafOut.set(l.id, new Set());
  for (const e of validEdges) {
    if (e.source !== e.target) {
      leafOut.get(e.source)?.add(e.target);
    }
  }

  // Group into hierarchy
  const languages = [...new Set(leaves.map((l) => l.language))];
  const multiLanguage = languages.length > 1;

  const root: TreeBuilderNode = {
    id: '__root__',
    kind: 'container',
    label: 'Architecture',
    fullName: '',
    language: languages[0] ?? '',
    children: new Map(),
    width: 0,
    height: 0,
    relX: 0,
    relY: 0,
    column: 0,
    leafIds: [],
  };

  for (const leaf of leaves) {
    const modulePath = granularity === 'modules' ? leaf.fullName : leaf.sublabel;
    const segments = splitSegments(modulePath);
    const containerSegments = granularity === 'modules' ? segments.slice(0, -1) : segments;
    const topSegments = multiLanguage
      ? [languageLabel(leaf.language), ...containerSegments]
      : containerSegments;

    let current = root;
    let pathAcc = multiLanguage ? leaf.language : '';

    for (const seg of topSegments) {
      pathAcc = pathAcc ? `${pathAcc}/${seg}` : seg;
      let child = current.children.get(seg);
      if (!child) {
        child = {
          id: `container:${leaf.language}:${pathAcc}`,
          kind: 'container',
          label: seg,
          fullName: pathAcc,
          language: leaf.language,
          children: new Map(),
          width: 0,
          height: 0,
          relX: 0,
          relY: 0,
          column: 0,
          leafIds: [],
        };
        current.children.set(seg, child);
      }
      current = child;
    }

    current.children.set(`leaf:${leaf.id}`, {
      id: leaf.id,
      kind: 'leaf',
      label: leaf.label,
      fullName: leaf.fullName,
      language: leaf.language,
      children: new Map(),
      leaf,
      width: LEAF_WIDTH,
      height: LEAF_HEIGHT,
      relX: 0,
      relY: 0,
      column: 0,
      leafIds: [leaf.id],
    });
  }

  compactTree(root, true);

  // Collect descendant leafIds bottom-up
  const collectLeaves = (node: TreeBuilderNode): string[] => {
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
  };
  collectLeaves(root);

  // Layout each container bottom-up using left-to-right column assignment
  const layoutContainer = (node: TreeBuilderNode, isRoot: boolean): void => {
    if (node.kind === 'leaf') return;

    const children = [...node.children.values()];
    for (const child of children) {
      layoutContainer(child, false);
    }

    if (children.length === 0) {
      node.width = LEAF_WIDTH;
      node.height = LEAF_HEIGHT;
      return;
    }

    // Build induced dependency graph between sibling children
    const leafToChild = new Map<string, string>();
    for (const child of children) {
      for (const lid of child.leafIds) {
        leafToChild.set(lid, child.id);
      }
    }

    const siblingIds = children.map((c) => c.id);
    const siblingOut = new Map<string, Set<string>>();
    for (const id of siblingIds) siblingOut.set(id, new Set());

    for (const child of children) {
      const out = siblingOut.get(child.id)!;
      for (const lid of child.leafIds) {
        for (const targetLeaf of leafOut.get(lid) ?? []) {
          const targetChild = leafToChild.get(targetLeaf);
          if (targetChild && targetChild !== child.id) {
            out.add(targetChild);
          }
        }
      }
    }

    const colOf = assignColumns(siblingIds, siblingOut);
    const columns = new Map<number, TreeBuilderNode[]>();
    for (const child of children) {
      const col = colOf.get(child.id) ?? 0;
      child.column = col;
      const list = columns.get(col) ?? [];
      list.push(child);
      columns.set(col, list);
    }

    const sortedCols = [...columns.keys()].sort((a, b) => a - b);

    // Sort items within each column: containers first, then higher total degree, then alphabetically
    for (const colIdx of sortedCols) {
      const list = columns.get(colIdx)!;
      list.sort((a, b) => {
        if (a.kind !== b.kind) return a.kind === 'container' ? -1 : 1;
        return a.label.localeCompare(b.label);
      });
    }

    const padX = isRoot ? 20 : CONTAINER_PAD_X;
    const padTop = isRoot ? 20 : CONTAINER_HEADER_H + 10;
    const padBottom = isRoot ? 20 : CONTAINER_PAD_BOTTOM;

    let curX = padX;
    let maxColHeight = 0;

    for (const colIdx of sortedCols) {
      const list = columns.get(colIdx)!;
      const colWidth = Math.max(...list.map((c) => c.width));
      let curY = padTop;

      for (const child of list) {
        child.relX = curX + (colWidth - child.width) / 2;
        child.relY = curY;
        curY += child.height + ROW_GAP;
      }

      const colHeight = curY - ROW_GAP - padTop;
      maxColHeight = Math.max(maxColHeight, colHeight);
      curX += colWidth + COL_GAP;
    }

    const innerWidth = curX - COL_GAP - padX;
    const headerMinWidth = isRoot ? 0 : Math.min(260, node.label.length * 7.5 + 48);
    node.width = Math.max(innerWidth + padX * 2, headerMinWidth);
    node.height = maxColHeight + padTop + padBottom;
  };

  layoutContainer(root, true);

  // Assign absolute coordinates top-down and materialize MapNodes
  const nodes: MapNode[] = [];
  const containers: MapNode[] = [];
  const leafNodes: MapNode[] = [];
  const nodeById = new Map<string, MapNode>();
  const leafMetricsById = new Map(leaves.map((l) => [l.id, l]));

  const materialize = (
    node: TreeBuilderNode,
    absX: number,
    absY: number,
    depth: number,
    parentId?: string,
  ): void => {
    if (node.id !== '__root__') {
      if (node.kind === 'leaf' && node.leaf) {
        const l = node.leaf;
        const mapNode: MapNode = {
          id: l.id,
          kind: 'leaf',
          label: l.label,
          fullName: l.fullName,
          sublabel: l.sublabel,
          language: l.language,
          depth,
          rect: { x: absX, y: absY, width: node.width, height: node.height },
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
        nodes.push(mapNode);
        leafNodes.push(mapNode);
        nodeById.set(mapNode.id, mapNode);
      } else if (node.kind === 'container') {
        const descLeaves = node.leafIds
          .map((id) => leafMetricsById.get(id))
          .filter((x): x is LeafData => x !== undefined);
        const hasOver = descLeaves.some((l) => l.health === 'over');
        const hasNear = descLeaves.some((l) => l.health === 'near');
        const health: ArchitectureHealth = hasOver ? 'over' : hasNear ? 'near' : 'within';
        const cycleSet = new Set(descLeaves.map((l) => l.cycle).filter((c) => c !== undefined));
        const totalCa = descLeaves.reduce((s, l) => s + l.ca, 0);
        const totalCe = descLeaves.reduce((s, l) => s + l.ce, 0);
        const instability = totalCa + totalCe > 0 ? totalCe / (totalCa + totalCe) : 0;

        const mapNode: MapNode = {
          id: node.id,
          kind: 'container',
          label: node.label,
          fullName: node.fullName,
          sublabel: `${languageLabel(node.language)} · ${descLeaves.length} ${granularity === 'modules' ? 'modules' : 'types'}`,
          language: node.language,
          depth,
          rect: { x: absX, y: absY, width: node.width, height: node.height },
          column: node.column,
          health,
          cycle: cycleSet.size === 1 ? [...cycleSet][0] : undefined,
          isolated: descLeaves.every((l) => l.isolated),
          ca: totalCa,
          ce: totalCe,
          instability,
          extraLabel: 'Contains',
          extraValue: `${descLeaves.length} ${granularity === 'modules' ? 'modules' : 'types'}`,
          childCount: node.children.size,
          parentId,
          leafIds: node.leafIds,
        };
        nodes.push(mapNode);
        containers.push(mapNode);
        nodeById.set(mapNode.id, mapNode);
      }
    }

    for (const child of node.children.values()) {
      materialize(
        child,
        absX + child.relX,
        absY + child.relY,
        node.id === '__root__' ? 0 : depth + 1,
        node.id === '__root__' ? undefined : node.id,
      );
    }
  };

  materialize(root, 0, 0, 0);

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
    containers,
    leaves: leafNodes,
    edges,
    width: root.width,
    height: root.height,
    truncatedCount,
  };
}
