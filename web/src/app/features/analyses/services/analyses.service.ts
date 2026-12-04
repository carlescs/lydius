import { httpResource } from '@angular/common/http';
import { inject, Injectable, Signal } from '@angular/core';
import { ApiService } from '../../../services/api.service';
import { AnalysisDetail } from '../models/analysis-detail.model';
import { PagedResult } from '../../../models/analysis.model';
import { FindingDetail, FindingFilter, FindingItem, FindingsPage } from '../models/finding.model';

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

  /** Findings of the baseline that the analysis no longer reports; they belong to the baseline analysis. */
  fixed(id: Signal<string | undefined>, page: Signal<number>) {
    return httpResource<PagedResult<FindingItem>>(() => {
      const analysisId = id();
      return analysisId
        ? {
            url: this.api.url(`/analyses/${encodeURIComponent(analysisId)}/fixed`),
            params: { page: page(), pageSize: AnalysesService.findingsPageSize },
          }
        : undefined;
    });
  }

  finding(analysisId: Signal<string | undefined>, findingId: Signal<string | undefined>) {
    return httpResource<FindingDetail>(() => {
      const analysis = analysisId();
      const finding = findingId();
      return analysis && finding
        ? this.api.url(
            `/analyses/${encodeURIComponent(analysis)}/findings/${encodeURIComponent(finding)}`,
          )
        : undefined;
    });
  }
}
