import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Severity } from '../../models/analysis.model';

/** Coloured label for a finding severity. */
@Component({
  selector: 'app-severity-badge',
  templateUrl: './severity-badge.component.html',
  styleUrl: './severity-badge.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SeverityBadgeComponent {
  readonly severity = input.required<Severity>();

  protected readonly cssClass = computed(() => this.severity().toLowerCase());
}
