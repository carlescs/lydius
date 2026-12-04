import { httpResource } from '@angular/common/http';
import { inject, Injectable, Signal } from '@angular/core';
import { ApiService } from '../../../services/api.service';
import { Overview } from '../models/overview.model';

/** Reads for the home page. Call from an injection context; the request follows `days`. */
@Injectable({ providedIn: 'root' })
export class OverviewService {
  private readonly api = inject(ApiService);

  overview(days: Signal<number>) {
    return httpResource<Overview>(() => ({
      url: this.api.url('/overview'),
      params: { days: days() },
    }));
  }
}
