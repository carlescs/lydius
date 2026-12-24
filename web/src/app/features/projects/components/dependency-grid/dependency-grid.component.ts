import { NgTemplateOutlet } from '@angular/common';
import { ScrollingModule } from '@angular/cdk/scrolling';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { InfiniteVirtualScrollDirective } from '../../../../components/virtual-scroll/infinite-virtual-scroll.directive';
import {
  DependencyItem,
  DependencySort,
  Ecosystem,
  ECOSYSTEM_LABELS,
  ECOSYSTEMS,
} from '../../models/dependency.model';
import { severityRank, worstAdvisory } from '../../services/dependency-graph';
import { NamePartsPipe } from '../../../../pipes/name-parts.pipe';

type DependencyRow =
  | {
      readonly kind: 'header';
      readonly key: string;
      readonly ecosystem: Ecosystem;
      readonly label: string;
      readonly total: number;
    }
  | {
      readonly kind: 'item';
      readonly key: string;
      readonly item: DependencyItem;
    };

/**
 * The dependencies as a sortable, virtual-scrolled table, one row per package, version and lockfile,
 * grouped by ecosystem (npm, NuGet, ...) under a heading row when there is more than one.
 */
@Component({
  selector: 'app-dependency-grid',
  imports: [
    NgTemplateOutlet,
    ScrollingModule,
    NamePartsPipe,
    RouterLink,
    SeverityBadgeComponent,
    InfiniteVirtualScrollDirective,
  ],
  templateUrl: './dependency-grid.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DependencyGridComponent {
  /** Already filtered. */
  readonly items = input.required<readonly DependencyItem[]>();
  /** For links to the advisories' findings. */
  readonly projectId = input.required<string>();
  readonly analysisId = input.required<string>();
  readonly sort = input<DependencySort>('name');
  readonly page = input(1);
  readonly sortChange = output<DependencySort>();
  readonly pageChange = output<number>();

  protected readonly trackByRow = (_: number, row: DependencyRow) => row.key;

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

  protected readonly rows = computed<readonly DependencyRow[]>(() => {
    const totals = new Map<Ecosystem, number>();
    for (const d of this.items()) totals.set(d.ecosystem, (totals.get(d.ecosystem) ?? 0) + 1);
    const showHeaders = this.showEcosystems();
    const result: DependencyRow[] = [];
    let currentEcosystem: Ecosystem | null = null;
    for (const d of this.sorted()) {
      if (showHeaders && d.ecosystem !== currentEcosystem) {
        currentEcosystem = d.ecosystem;
        result.push({
          kind: 'header',
          key: `header:${d.ecosystem}`,
          ecosystem: d.ecosystem,
          label: ECOSYSTEM_LABELS[d.ecosystem] ?? d.ecosystem,
          total: totals.get(d.ecosystem) ?? 0,
        });
      }
      result.push({ kind: 'item', key: `item:${d.id}`, item: d });
    }
    return result;
  });

  /** Columns of a row, for the heading rows' span. */
  protected readonly columns = computed(() => (this.showLockfile() ? 5 : 4));
}
