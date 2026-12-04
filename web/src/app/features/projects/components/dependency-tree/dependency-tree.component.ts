import { ChangeDetectionStrategy, Component, computed, input, linkedSignal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IconComponent } from '../../../../components/icon/icon.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { Severity } from '../../../../models/analysis.model';
import { DependencyFilter, DependencyItem } from '../../models/dependency.model';
import {
  buildGraph,
  isFiltering,
  leadingTo,
  matches,
  worstBelow,
} from '../../services/dependency-graph';

const DOT_COLOURS: Record<Severity, string> = {
  Critical: 'bg-severity-critical',
  High: 'bg-severity-high',
  Medium: 'bg-severity-medium',
  Low: 'bg-severity-low',
  Info: 'bg-severity-info',
};

/** One visible line of the tree. */
interface TreeRow {
  /** The path of ids from the root, joined by `/`: a package can appear under several parents. */
  readonly key: string;
  readonly item: DependencyItem;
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

/**
 * The dependencies as a tree per lockfile: direct dependencies at the top, each opening onto the
 * packages it depends on. While filtering, only the branches that lead to a match are shown, opened.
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
  readonly analysisId = input.required<string>();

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
  protected readonly lockfiles = computed(() => this.layout().lockfiles);

  private readonly layout = computed(() => {
    const graph = this.graph();
    const relevant = this.relevant();
    const toggled = this.toggled();
    const worst = this.worstBelow();
    const filter = this.filter();
    let total = 0;
    let truncated = false;

    const lockfiles: LockfileRows[] = [];
    for (const lockfile of graph.lockfiles) {
      if (filter.lockfile && lockfile.path !== filter.lockfile) continue;
      const rows: TreeRow[] = [];
      const visit = (
        item: DependencyItem,
        depth: number,
        ancestors: readonly number[],
        key: string,
      ) => {
        if (total >= DependencyTreeComponent.maxRows) {
          truncated = true;
          return;
        }
        const circular = ancestors.includes(item.id);
        const children = (graph.children.get(item.id) ?? []).filter(
          (id) => !relevant || relevant.shown.has(id),
        );
        const expandable = !circular && children.length > 0;
        const expanded = expandable && !!relevant !== toggled.has(key);
        rows.push({
          key,
          item,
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

      const roots = lockfile.roots.filter((d) => !relevant || relevant.shown.has(d.id));
      for (const root of roots) visit(root, 1, [], `${root.id}`);
      if (rows.length > 0 || !relevant) {
        lockfiles.push({ path: lockfile.path, count: lockfile.items.length, rows });
      }
    }

    return { lockfiles, truncated };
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
  protected collapseAll(): void {
    // Unfiltered, closed is the default; filtered, every open line has to be toggled.
    const relevant = this.relevant();
    this.toggled.set(
      relevant
        ? new Set(
            this.lockfiles()
              .flatMap((l) => l.rows)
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
