import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Params, RouterLink } from '@angular/router';
import { AnalysisSummary, blockingCount, hasBlockingIssues } from '../../models/analysis.model';
import { IconComponent } from '../icon/icon.component';

/**
 * An analysis's quality gate as the headline of a page: passed or failed, why, and for a failed gate a link to the
 * issues that fail it (ADR 0070). Content projected with `verdictHeading` goes above the verdict; other content
 * below it. The host is the tinted panel; `framed` gives it its own border, for when it stands alone.
 */
@Component({
  selector: 'app-gate-verdict',
  imports: [RouterLink, IconComponent],
  templateUrl: './gate-verdict.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'flex flex-col gap-2 px-5 py-4',
    '[class.bg-success-soft/60]': 'passed()',
    '[class.bg-danger-soft/60]': '!passed()',
    '[class.rounded-lg]': 'framed()',
    '[class.border]': 'framed()',
    '[class.border-success/30]': 'framed() && passed()',
    '[class.border-danger/30]': 'framed() && !passed()',
    'data-testid': 'gate-verdict',
  },
})
export class GateVerdictComponent {
  readonly analysis = input.required<AnalysisSummary>();
  /** The analysis page's route, for the link to its blocking issues. */
  readonly analysisLink = input.required<readonly unknown[]>();
  /** The query string of the blocking issues' list; the analysis page's own `blocking` view when missing. */
  readonly blockingParams = input<Params>({ blocking: true });
  readonly framed = input(false);

  protected readonly passed = computed(() => this.analysis().gate === 'Passed');
  protected readonly showBlocking = computed(() => hasBlockingIssues(this.analysis()));

  /** "Show the 14 blocking issues"; without a number when several conditions failed, as they can overlap. */
  protected readonly blockingLabel = computed(() => {
    const count = blockingCount(this.analysis());
    if (count === 1) return 'Show the blocking issue';
    return count === null ? 'Show the blocking issues' : `Show the ${count} blocking issues`;
  });
}
