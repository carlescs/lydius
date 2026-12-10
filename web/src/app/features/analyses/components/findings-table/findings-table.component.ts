import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Params, RouterLink } from '@angular/router';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { FindingItem } from '../../models/finding.model';
import { DismissalReasonPipe } from '../../pipes/dismissal-reason.pipe';
import { FindingKindPipe } from '../../pipes/finding-kind.pipe';

/**
 * Findings of one analysis, as given (already filtered, sorted and paged by the server). Each message
 * links to the finding's page, which shows the affected code, or for fixed findings to the fix. Dismissed findings are marked and muted.
 */
@Component({
  selector: 'app-findings-table',
  imports: [RouterLink, SeverityBadgeComponent, DismissalReasonPipe, FindingKindPipe],
  templateUrl: './findings-table.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FindingsTableComponent {
  /** The listed analysis; a finding of another analysis (`FindingItem.analysisId`) links to its own. */
  readonly analysisId = input.required<string>();
  readonly findings = input.required<readonly FindingItem[]>();
  /**
   * For the baseline's findings an analysis fixed: that analysis. Each message then links to the
   * fix (the code before and after) instead of the finding's page.
   */
  readonly fixedIn = input<string | null>(null);
  /**
   * The list's filter, passed on to each finding's page so it links back to this list and to the previous
   * and next finding in it.
   */
  readonly listParams = input<Params | null>(null);
}
