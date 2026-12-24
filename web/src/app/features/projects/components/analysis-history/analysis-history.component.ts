import { ScrollingModule } from '@angular/cdk/scrolling';
import { booleanAttribute, ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { InfiniteVirtualScrollDirective } from '../../../../components/virtual-scroll/infinite-virtual-scroll.directive';
import { AnalysisSummary } from '../../../../models/analysis.model';
import { CoveragePercentPipe } from '../../../../pipes/coverage-percent.pipe';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { WhenPipe } from '../../../../pipes/when.pipe';

/** Analyses of a branch, newest first, with their gate and code issues. Long lists load as they scroll. */
@Component({
  selector: 'app-analysis-history',
  imports: [
    RouterLink,
    ScrollingModule,
    GateBadgeComponent,
    InfiniteVirtualScrollDirective,
    CoveragePercentPipe,
    ShortShaPipe,
    WhenPipe,
  ],
  templateUrl: './analysis-history.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
})
export class AnalysisHistoryComponent {
  readonly projectId = input.required<string>();
  readonly analyses = input.required<readonly AnalysisSummary[]>();
  readonly hasMore = input(false, { transform: booleanAttribute });
  readonly loading = input(false, { transform: booleanAttribute });
  readonly loadMore = output<void>();

  protected readonly trackByAnalysisId = (_: number, a: AnalysisSummary) => a.id;
}
