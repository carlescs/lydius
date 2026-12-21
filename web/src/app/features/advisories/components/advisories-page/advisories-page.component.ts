import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ListToolbarComponent } from '../../../../components/list-toolbar/list-toolbar.component';
import { ActiveFilter } from '../../../../components/list-toolbar/list-toolbar.model';
import { PagerComponent } from '../../../../components/pager/pager.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import {
  ADVISORY_SORT_OPTIONS,
  AdvisoryListItem,
  ECOSYSTEMS,
  Ecosystem,
} from '../../models/advisory.model';
import { AdvisoriesService } from '../../services/advisories.service';

/**
 * `/advisories`: every OSV advisory (CVE/GHSA) the server synced, with text search, severity and
 * ecosystem filters, and server-side sorting and paging. All state lives in the query string
 * (`?q=…&severity=High&ecosystem=npm&sort=published&page=2`, ADR 0006, ADR 0058).
 */
@Component({
  selector: 'app-advisories-page',
  imports: [
    DatePipe,
    RouterLink,
    SkeletonComponent,
    LoadErrorComponent,
    ListToolbarComponent,
    PagerComponent,
    SeverityBadgeComponent,
  ],
  templateUrl: './advisories-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdvisoriesPageComponent {
  private readonly service = inject(AdvisoriesService);
  private readonly router = inject(Router);

  /** Query parameters. */
  readonly q = input<string, unknown>('', {
    transform: (v) => (typeof v === 'string' ? v : ''),
  });
  readonly severity = input(undefined, {
    transform: (v: unknown): Severity | undefined => SEVERITIES.find((s) => s === v),
  });
  readonly ecosystem = input(undefined, {
    transform: (v: unknown): Ecosystem | undefined => ECOSYSTEMS.find((e) => e === v),
  });
  readonly sort = input('severity', {
    transform: (v: unknown) =>
      ADVISORY_SORT_OPTIONS.some((o) => o.value === v) ? (v as string) : 'severity',
  });
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, Math.trunc(Number(v)) || 1) });

  protected readonly severities = SEVERITIES;
  protected readonly ecosystems = ECOSYSTEMS;
  protected readonly sortOptions = ADVISORY_SORT_OPTIONS;

  protected readonly result = this.service.page(() => ({
    q: this.q().trim() || undefined,
    severity: this.severity(),
    ecosystem: this.ecosystem(),
    sort: this.sort(),
    page: this.page(),
  }));

  protected readonly items = computed(() =>
    this.result.hasValue() ? this.result.value().items : [],
  );

  protected readonly activeFilters = computed<readonly ActiveFilter[]>(() => [
    ...(this.q().trim() ? [{ key: 'q', label: `“${this.q().trim()}”` }] : []),
    ...(this.severity() ? [{ key: 'severity', label: this.severity()! }] : []),
    ...(this.ecosystem() ? [{ key: 'ecosystem', label: this.ecosystem()! }] : []),
  ]);

  protected readonly summary = computed(() => {
    if (!this.result.hasValue()) return '';
    const result = this.result.value();
    const noun = result.total === 1 ? 'advisory' : 'advisories';
    return this.activeFilters().length > 0
      ? `${result.total} ${noun} matching`
      : `${result.total} ${noun}`;
  });

  protected setParam(name: string, value: string | number): void {
    void this.router.navigate([], {
      queryParams: {
        [name]:
          value === '' ||
          (name === 'page' && value === 1) ||
          (name === 'sort' && value === 'severity')
            ? null
            : value,
        ...(name !== 'page' ? { page: null } : {}),
      },
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilters(): void {
    void this.router.navigate([], {
      queryParams: { q: null, severity: null, ecosystem: null, page: null },
      queryParamsHandling: 'merge',
    });
  }

  protected onPageChange(page: number): void {
    this.setParam('page', page);
  }

  /** The packages a list item affects, as a compact label. */
  protected packageLabel(item: AdvisoryListItem): string {
    return [...new Set(item.packages.map((p) => `${p.ecosystem}:${p.name}`))].join(', ');
  }
}
