import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { LiveUpdatesService } from '../../services/live-updates.service';
import { IconComponent } from '../icon/icon.component';

/**
 * Whether the page is kept up to date (ADR 0056): a green pill with a pinging dot and "Live" while connected, an
 * amber pill with a pulsing warning and "Reconnecting…" once the connection is lost, which a click retries at once.
 * Nothing is shown until the first attempt has had its answer, so a page does not flash a warning while it opens.
 * `compact` shows the dot alone.
 */
@Component({
  selector: 'app-live-indicator',
  imports: [IconComponent],
  templateUrl: './live-indicator.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LiveIndicatorComponent {
  protected readonly live = inject(LiveUpdatesService);
  /** Dot only, for the collapsed sidebar. */
  readonly compact = input(false);
}
