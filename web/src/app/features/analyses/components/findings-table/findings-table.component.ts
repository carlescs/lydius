import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { FindingItem } from '../../models/finding.model';

/**
 * Findings of one analysis, as given (already filtered, sorted and paged by the server). Each message
 * links to the finding's page, which shows the affected code.
 */
@Component({
  selector: 'app-findings-table',
  imports: [RouterLink, SeverityBadgeComponent],
  templateUrl: './findings-table.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FindingsTableComponent {
  readonly analysisId = input.required<string>();
  readonly findings = input.required<readonly FindingItem[]>();
}
