import { httpResource } from '@angular/common/http';
import { inject, Injectable, Signal } from '@angular/core';
import { ApiService } from '../../../services/api.service';
import { AnalysisDetail } from '../models/analysis-detail.model';
import { FindingFilter, FindingsPage } from '../models/finding.model';

/**
 * Reads for the analyses feature. Methods return `httpResource`s, so call them from an injection
 * context (a component field initializer); requests follow the signals passed in.
 */
@Injectable({ providedIn: 'root' })
export class AnalysesService {
  private readonly api = inject(ApiService);

  static readonly findingsPageSize = 50;

  analysis(id: Signal<string | undefined>) {
    return httpResource<AnalysisDetail>(() => {
      const analysisId = id();
      return analysisId ? this.api.url(`/analyses/${encodeURIComponent(analysisId)}`) : undefined;
    });
  }

  findings(id: Signal<string | undefined>, filter: Signal<FindingFilter>) {
    return httpResource<FindingsPage>(() => {
      const analysisId = id();
      if (!analysisId) {
        return undefined;
      }

      const { severity, ruleId, newOnly, page } = filter();
      const params: Record<string, string | number | boolean> = {
        page,
        pageSize: AnalysesService.findingsPageSize,
      };
      if (severity) params['severity'] = severity;
      if (ruleId) params['ruleId'] = ruleId;
      if (newOnly) params['newOnly'] = true;
      return { url: this.api.url(`/analyses/${encodeURIComponent(analysisId)}/findings`), params };
    });
  }
}
