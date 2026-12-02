import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { GateStatus } from '../../models/analysis.model';

/** Passed/Failed pill for an analysis's quality gate. */
@Component({
  selector: 'app-gate-badge',
  templateUrl: './gate-badge.component.html',
  styleUrl: './gate-badge.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[attr.title]': 'reason() || null' },
})
export class GateBadgeComponent {
  readonly status = input.required<GateStatus>();
  readonly reason = input<string>('');
}
