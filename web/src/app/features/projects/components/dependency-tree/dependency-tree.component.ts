import { ChangeDetectionStrategy, Component, computed, input, linkedSignal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IconComponent } from '../../../../components/icon/icon.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { Severity } from '../../../../models/analysis.model';
import {
  DependencyFilter,
  DependencyItem,
  Ecosystem,
  ECOSYSTEM_LABELS,
} from '../../models/dependency.model';
import {
  buildGraph,
  isFiltering,
  leadingTo,
  matches,
  severityRank,
  worstAdvisory,
  worstBelow,
} from '../../services/dependency-graph';

const DOT_COLOURS: Record<Severity, string> = {
  Critical: 'bg-severity-critical',
  High: 'bg-severity-high',
  Medium: 'bg-severity-medium',
  Low: 'bg-severity-low',
  Info: 'bg-severity-info',
};

/** One visible line of the tree: a package, or the group of transitive packages no direct one leads to. */
interface TreeRow {
  /** The path of ids from the root, joined by `/`: a package can appear under several parents. */
  readonly key: string;
  /** Undefined for the group line. */
  readonly item: DependencyItem | undefined;
  /** For the group line: how many packages it starts from. */
  readonly groupSize: number;
  readonly depth: number;
  readonly expandable: boolean;
  readonly expanded: boolean;
  /** The package is already an ancestor of this line: shown, not expanded again. */
  readonly circular: boolean;
  /** Passes the filter (rows above it are shown only as the way to it). */
  readonly match: boolean;
  /** Most severe advisory of a package somewhere below this one. */
  readonly worstBelow: Severity | undefined;
}

interface LockfileRows {
  readonly path: string;
  readonly count: number;
  readonly rows: readonly TreeRow[];
}

interface EcosystemRows {
  readonly ecosystem: Ecosystem;
  readonly label: string;
  readonly lockfiles: readonly LockfileRows[];
}

/** Key of a lockfile's group line; package keys are ids, so they never clash. */
const groupKey = (path: string) => `unreached:${path}`;

/**
 * The dependencies as a tree per lockfile, lockfiles grouped by ecosystem: direct dependencies at the
 * top, each opening onto the transitive packages it depends on. Transitive packages no direct one
 * leads to sit under one group line at the end, so the top level holds only direct dependencies.
 * While filtering, only the branches that lead to a match are shown, opened.
 */
@Component({
  selector: 'app-dependency-tree',
  imports: [RouterLink, IconComponent, SeverityBadgeComponent],
  templateUrl: './dependency-tree.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DependencyTreeComponent {
  /** Most lines drawn at once, so a huge graph opened deep cannot hang the page. */
  static readonly maxRows = 5000;

  /** All dependencies of the analysis (the tree filters them itself). */
  readonly items = input.required<readonly DependencyItem[]>();
  readonly filter = input.required<DependencyFilter>();
  /** For links to the advisories' findings. */
  readonly projectId = input.required<string>();
  readonly analysisId = input.required<string>();
  /** When false, the parent page renders Collapse all in its unified toolbar. */
  readonly showCollapseButton = input(true);

  protected readonly dotColours = DOT_COLOURS;
  protected readonly maxRows = DependencyTreeComponent.maxRows;
  protected readonly graph = computed(() => buildGraph(this.items()));
  private readonly worstBelow = computed(() => worstBelow(this.graph()));

  /** Ids that pass the filter, and every package leading to one. Undefined when not filtering. */
  private readonly relevant = computed(() => {
    const filter = this.filter();
    if (!isFiltering(filter)) return undefined;
    const graph = this.graph();
    const matching = new Set(
      [...graph.byId.values()].filter((d) => matches(d, filter)).map((d) => d.id),
    );
    return { matching, shown: leadingTo(graph, matching) };
  });

  /**
   * Lines the user opened or closed, by key. Unfiltered, lines start closed; filtered, lines on the
   * way to a match start open. Cleared when the filter changes.
   */
  private readonly toggled = linkedSignal<DependencyFilter, ReadonlySet<string>>({
    source: this.filter,
    computation: () => new Set<string>(),
  });

  protected readonly truncated = computed(() => this.layout().truncated);
  readonly ecosystems = computed(() => this.layout().ecosystems);
  private readonly rows = computed(() =>
    this.ecosystems().flatMap((e) => e.lockfiles.flatMap((l) => l.rows)),
  );

  private readonly layout = computed(() => {
    const graph = this.graph();
    const relevant = this.relevant();
    const toggled = this.toggled();
    const worst = this.worstBelow();
    const filter = this.filter();
    const shown = (d: DependencyItem) => !relevant || relevant.shown.has(d.id);
    let total = 0;
    let truncated = false;

    const ecosystems: { ecosystem: Ecosystem; label: string; lockfiles: LockfileRows[] }[] = [];
    for (const lockfile of graph.lockfiles) {
      if (filter.lockfile && lockfile.path !== filter.lockfile) continue;
      if (filter.ecosystem && lockfile.ecosystem !== filter.ecosystem) continue;
      const rows: TreeRow[] = [];
      const full = () => {
        if (total < DependencyTreeComponent.maxRows) return false;
        truncated = true;
        return true;
      };
      const visit = (
        item: DependencyItem,
        depth: number,
        ancestors: readonly number[],
        key: string,
      ) => {
        if (full()) return;
        const circular = ancestors.includes(item.id);
        const children = (graph.children.get(item.id) ?? []).filter((id) =>
          shown(graph.byId.get(id)!),
        );
        const expandable = !circular && children.length > 0;
        const expanded = expandable && !!relevant !== toggled.has(key);
        rows.push({
          key,
          item,
          groupSize: 0,
          depth,
          expandable,
          expanded,
          circular,
          match: !relevant || relevant.matching.has(item.id),
          worstBelow: worst.get(item.id),
        });
        total++;
        if (expanded) {
          for (const id of children) {
            visit(graph.byId.get(id)!, depth + 1, [...ancestors, item.id], `${key}/${id}`);
          }
        }
      };

      for (const root of lockfile.direct.filter(shown)) visit(root, 1, [], `${root.id}`);

      const unreached = lockfile.unreached.filter(shown);
      if (unreached.length > 0 && !full()) {
        const key = groupKey(lockfile.path);
        const expanded = !!relevant !== toggled.has(key);
        rows.push({
          key,
          item: undefined,
          groupSize: unreached.length,
          depth: 1,
          expandable: true,
          expanded,
          circular: false,
          match: false,
          worstBelow: unreached
            .map((d) => worstAdvisory(d) ?? worst.get(d.id))
            .reduce<Severity | undefined>(
              (a, b) => (severityRank(b) > severityRank(a) ? b : a),
              undefined,
            ),
        });
        total++;
        if (expanded) {
          for (const root of unreached) visit(root, 2, [], `${key}/${root.id}`);
        }
      }

      if (rows.length > 0 || !relevant) {
        let group = ecosystems.at(-1);
        if (group?.ecosystem !== lockfile.ecosystem) {
          group = {
            ecosystem: lockfile.ecosystem,
            label: ECOSYSTEM_LABELS[lockfile.ecosystem] ?? lockfile.ecosystem,
            lockfiles: [],
          };
          ecosystems.push(group);
        }
        group.lockfiles.push({ path: lockfile.path, count: lockfile.items.length, rows });
      }
    }

    return { ecosystems: ecosystems as readonly EcosystemRows[], truncated };
  });

  protected toggle(row: TreeRow): void {
    if (!row.expandable) return;
    this.toggled.update((current) => {
      const next = new Set(current);
      if (next.has(row.key)) next.delete(row.key);
      else next.add(row.key);
      return next;
    });
  }

  /** Closes every line. */
  collapseAll(): void {
    // Unfiltered, closed is the default; filtered, every open line has to be toggled.
    const relevant = this.relevant();
    this.toggled.set(
      relevant
        ? new Set(
            this.rows()
              .filter((r) => r.expanded)
              .map((r) => r.key),
          )
        : new Set(),
    );
  }

  /** Arrow keys open and close lines, as in a tree view. */
  protected onKey(event: KeyboardEvent, row: TreeRow): void {
    if (
      (event.key === 'ArrowRight' && !row.expanded) ||
      (event.key === 'ArrowLeft' && row.expanded)
    ) {
      event.preventDefault();
      this.toggle(row);
    }
  }
}
