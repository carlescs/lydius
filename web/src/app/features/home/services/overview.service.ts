import { httpResource } from '@angular/common/http';
import { inject, Injectable, Signal } from '@angular/core';
import { PagedResult } from '../../../models/analysis.model';
import { ApiService } from '../../../services/api.service';
import { LiveUpdatesService } from '../../../services/live-updates.service';
import { FeedScope, Overview, VulnerabilityFeedItem } from '../models/overview.model';

/** Reads for the home page. Call from an injection context; the requests follow the signals. */
@Injectable({ providedIn: 'root' })
export class OverviewService {
  private readonly api = inject(ApiService);
  private readonly live = inject(LiveUpdatesService);

  overview(days: Signal<number>) {
    return this.live.keepFresh(
      httpResource<Overview>(() => ({
        url: this.api.url('/overview'),
        params: { days: days() },
      })),
    );
  }

  /** A page (from 1) of the advisories, newest published first. */
  vulnerabilities(scope: Signal<FeedScope>, page: Signal<number>) {
    return this.live.keepFresh(
      httpResource<PagedResult<VulnerabilityFeedItem>>(() => ({
        url: this.api.url('/vulnerabilities'),
        params: { scope: scope(), page: page() },
      })),
    );
  }
}
