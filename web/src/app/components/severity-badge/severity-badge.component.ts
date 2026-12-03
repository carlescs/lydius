import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Severity } from '../../models/analysis.model';

const COLOURS: Record<Severity, string> = {
  Critical: 'bg-severity-critical text-white',
  High: 'bg-severity-high text-white',
  Medium: 'bg-severity-medium text-[#1b1e28]',
  Low: 'bg-severity-low text-white',
  Info: 'bg-severity-info text-white',
};

/** Coloured label for a finding severity. */
@Component({
  selector: 'app-severity-badge',
  templateUrl: './severity-badge.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SeverityBadgeComponent {
  readonly severity = input.required<Severity>();

  protected readonly colours = computed(() => COLOURS[this.severity()]);
}
