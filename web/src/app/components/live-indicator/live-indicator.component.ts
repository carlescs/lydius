import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { LiveUpdatesService } from '../../services/live-updates.service';

/**
 * Whether the page is kept up to date (ADR 0056), kept quiet: a small dim green dot and "Live" while connected, a
 * small amber dot and "Reconnecting…" once the connection is lost, which a click retries at once. Nothing is shown
 * until the first attempt has had its answer, so a page does not flash a warning while it opens. `compact` shows the
 * dot alone, shrinking the label away so the dot stays centred while the sidebar collapses.
 */
@Component({
  selector: 'app-live-indicator',
  templateUrl: './live-indicator.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LiveIndicatorComponent {
  protected readonly live = inject(LiveUpdatesService);
  /** Dot only, for the collapsed sidebar. */
  readonly compact = input(false);
}
