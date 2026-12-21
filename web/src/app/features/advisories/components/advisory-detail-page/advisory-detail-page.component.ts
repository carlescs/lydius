import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { AdvisoryRangeEvent } from '../../models/advisory.model';
import { AdvisoriesService } from '../../services/advisories.service';

/**
 * `/advisories/:id`: full detail of one advisory — its aliases (CVEs), severity, dates, and the
 * affected version ranges of every package it affects.
 */
@Component({
  selector: 'app-advisory-detail-page',
  imports: [
    DatePipe,
    RouterLink,
    SkeletonComponent,
    LoadErrorComponent,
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
