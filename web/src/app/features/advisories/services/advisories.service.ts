import { httpResource } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { ApiService } from '../../../services/api.service';
import { LiveUpdatesService } from '../../../services/live-updates.service';
import { AdvisoryDetail, AdvisoryPage } from '../models/advisory.model';

/** Query params of the advisory list: filters, sort and paging live in the query string (ADR 0006). */
export interface AdvisoryListParams {
  readonly scope?: string;
  readonly q?: string;
  readonly severity?: string;
  readonly ecosystem?: string;
  readonly sort?: string;
  readonly dir?: string;
  readonly page?: number;
}

/** The OSV advisories (CVEs) the server synced, for the dashboard's advisory pages. */
@Injectable({ providedIn: 'root' })
export class AdvisoriesService {
  private readonly api = inject(ApiService);
  private readonly live = inject(LiveUpdatesService);

  /** A page of advisories. Re-runs when the params signals change. */
  page(params: () => AdvisoryListParams) {
    return httpResource<AdvisoryPage>(() => {
      const p = params();
      const search: Record<string, string | number> = {};
      if (p.scope) search['scope'] = p.scope;
      if (p.q) search['q'] = p.q;
      if (p.severity) search['severity'] = p.severity;
      if (p.ecosystem) search['ecosystem'] = p.ecosystem;
      if (p.sort) search['sort'] = p.sort;
      if (p.dir) search['dir'] = p.dir;
      if (p.page) search['page'] = p.page;
      return { url: this.api.url('/advisories'), params: search };
    });
  }

  /** Full detail of one advisory. Call from an injection context. */
  detail(id: () => string) {
    return this.live.keepFresh(
      httpResource<AdvisoryDetail>(() => {
        const value = id();
        return value ? this.api.url(`/advisories/${encodeURIComponent(value)}`) : undefined;
      }),
    );
  }
}
