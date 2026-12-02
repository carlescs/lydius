import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { FindingItem } from '../../models/finding.model';

/** Findings of one analysis, as given (already filtered, sorted and paged by the server). */
@Component({
  selector: 'app-findings-table',
  imports: [SeverityBadgeComponent],
  templateUrl: './findings-table.component.html',
  styleUrl: './findings-table.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FindingsTableComponent {
  readonly findings = input.required<readonly FindingItem[]>();
}
