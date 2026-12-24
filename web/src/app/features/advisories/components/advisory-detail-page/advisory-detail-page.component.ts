import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { PageErrorComponent } from '../../../../components/page-error/page-error.component';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { AdvisoryDetail, AdvisoryRangeEvent } from '../../models/advisory.model';
import { pageTitle } from '../../../../services/page-title';
import { AdvisoriesService } from '../../services/advisories.service';

/**
 * `/advisories/:id`: full detail of one advisory: its aliases (CVEs), severity and dates, the projects
 * it is open in (ADR 0085), and the affected version ranges of every package.
 */
@Component({
  selector: 'app-advisory-detail-page',
  imports: [
    DatePipe,
    RouterLink,
    SkeletonComponent,
    PageErrorComponent,
    PageHeaderComponent,
    IconComponent,
    SeverityBadgeComponent,
  ],
  templateUrl: './advisory-detail-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdvisoryDetailPageComponent {
  private readonly service = inject(AdvisoriesService);

  /** The advisory id, from the route. */
  readonly id = input.required<string>();

  protected readonly result = this.service.detail(() => this.id());
  protected readonly advisory = computed(() =>
    this.result.hasValue() ? this.result.value() : undefined,
  );

  private readonly tabTitle = pageTitle(this.result, (a) => [a.id, 'Advisories']);

  /** A project counts once, however many of its lockfiles bring the package. */
  protected projectCount(a: AdvisoryDetail): number {
    return new Set(a.affected.map((p) => p.projectId)).size;
  }

  /** External OSV page for this advisory. */
  protected osvUrl(id: string): string {
    return `https://osv.dev/vulnerability/${encodeURIComponent(id)}`;
  }

  /** Human-readable label of one affected-range event. */
  protected eventLabel(event: AdvisoryRangeEvent): string {
    if (event.introduced !== null) return `introduced ${event.introduced}`;
    if (event.fixed !== null) return `fixed ${event.fixed}`;
    if (event.lastAffected !== null) return `last affected ${event.lastAffected}`;
    if (event.limit !== null) return `limit ${event.limit}`;
    return '';
  }
}
