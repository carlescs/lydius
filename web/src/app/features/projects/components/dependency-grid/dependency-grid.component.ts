import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PagerComponent } from '../../../../components/pager/pager.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { DependencyItem, DependencySort } from '../../models/dependency.model';
import { severityRank, worstAdvisory } from '../../services/dependency-graph';

/** The dependencies as a sortable, paged table, one row per package, version and lockfile. */
@Component({
  selector: 'app-dependency-grid',
  imports: [RouterLink, PagerComponent, SeverityBadgeComponent],
  templateUrl: './dependency-grid.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DependencyGridComponent {
  static readonly pageSize = 100;

  /** Already filtered. */
  readonly items = input.required<readonly DependencyItem[]>();
  /** For links to the advisories' findings. */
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

  protected readonly sorted = computed(() => {
    const items = [...this.items()];
    if (this.sort() === 'severity') {
      // Stable: equal severities keep the name order the server sent.
      items.sort((a, b) => severityRank(worstAdvisory(b)) - severityRank(worstAdvisory(a)));
    }
    return items;
  });

  /** The requested page, or the last one when the list has shrunk below it. */
  protected readonly currentPage = computed(() =>
    Math.min(this.page(), Math.max(1, Math.ceil(this.items().length / this.pageSize))),
  );

  protected readonly rows = computed(() => {
    const start = (this.currentPage() - 1) * this.pageSize;
    return this.sorted().slice(start, start + this.pageSize);
  });
}
