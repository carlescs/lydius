import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PagerComponent } from '../../../../components/pager/pager.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import {
  DependencyItem,
  DependencySort,
  Ecosystem,
  ECOSYSTEM_LABELS,
  ECOSYSTEMS,
} from '../../models/dependency.model';
import { severityRank, worstAdvisory } from '../../services/dependency-graph';
import { NamePartsPipe } from '../../../../pipes/name-parts.pipe';

/** A page's rows, in runs of one ecosystem. */
interface EcosystemRows {
  readonly ecosystem: Ecosystem;
  readonly label: string;
  /** Packages of the ecosystem in the whole list, not only on this page. */
  readonly total: number;
  readonly items: readonly DependencyItem[];
}

/**
 * The dependencies as a sortable, paged table, one row per package, version and lockfile, grouped by
 * ecosystem (npm, NuGet, ...) under a heading row when there is more than one.
 */
@Component({
  selector: 'app-dependency-grid',
  imports: [NamePartsPipe, RouterLink, PagerComponent, SeverityBadgeComponent],
  templateUrl: './dependency-grid.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DependencyGridComponent {
  static readonly pageSize = 100;

  /** Already filtered. */
  readonly items = input.required<readonly DependencyItem[]>();
  /** For links to the advisories' findings. */
  readonly projectId = input.required<string>();
  readonly analysisId = input.required<string>();
  readonly sort = input<DependencySort>('name');
  readonly page = input(1);
  readonly sortChange = output<DependencySort>();
  readonly pageChange = output<number>();

  protected readonly pageSize = DependencyGridComponent.pageSize;

  /** The lockfile column is left out when there is only one. */
  protected readonly showLockfile = computed(
    () => new Set(this.items().map((d) => d.manifestPath)).size > 1,
  );

  /** The heading rows are left out when every package comes from one ecosystem. */
  protected readonly showEcosystems = computed(
    () => new Set(this.items().map((d) => d.ecosystem)).size > 1,
  );

  protected readonly sorted = computed(() => {
    const items = [...this.items()];
    const rank = (d: DependencyItem) => ECOSYSTEMS.indexOf(d.ecosystem);
    // Stable: equal keys keep the name order the server sent.
    items.sort(
      (a, b) =>
        rank(a) - rank(b) ||
        (this.sort() === 'severity'
          ? severityRank(worstAdvisory(b)) - severityRank(worstAdvisory(a))
          : 0),
    );
    return items;
  });

  /** The requested page, or the last one when the list has shrunk below it. */
  protected readonly currentPage = computed(() =>
    Math.min(this.page(), Math.max(1, Math.ceil(this.items().length / this.pageSize))),
  );

  protected readonly groups = computed(() => {
    const start = (this.currentPage() - 1) * this.pageSize;
    const totals = new Map<Ecosystem, number>();
    for (const d of this.items()) totals.set(d.ecosystem, (totals.get(d.ecosystem) ?? 0) + 1);
    const groups: {
      ecosystem: Ecosystem;
      label: string;
      total: number;
      items: DependencyItem[];
    }[] = [];
    for (const d of this.sorted().slice(start, start + this.pageSize)) {
      const last = groups.at(-1);
      if (last?.ecosystem === d.ecosystem) last.items.push(d);
      else
        groups.push({
          ecosystem: d.ecosystem,
          label: ECOSYSTEM_LABELS[d.ecosystem] ?? d.ecosystem,
          total: totals.get(d.ecosystem) ?? 0,
          items: [d],
        });
    }
    return groups as readonly EcosystemRows[];
  });

  /** Columns of a row, for the heading rows' span. */
  protected readonly columns = computed(() => (this.showLockfile() ? 5 : 4));
}
