import { httpResource } from '@angular/common/http';
import { inject, Injectable, Signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiService } from '../../../services/api.service';
import { LiveUpdatesService } from '../../../services/live-updates.service';
import { AnalysisDetail } from '../models/analysis-detail.model';
import {
  ArchitectureFilter,
  ArchitectureGraphResponse,
  ArchitectureMetricsResponse,
} from '../models/architecture.model';
import { CoverageFileDetail, CoverageFilesPage, CoverageFilter } from '../models/coverage.model';
import { PagedResult } from '../../../models/analysis.model';
import {
  codeSmellOf,
  DismissalReason,
  FindingCategory,
  FindingDetail,
  FindingFilter,
  FindingItem,
  FindingNeighbours,
  FindingScope,
  FindingsPage,
  FixedFindingDetail,
  hotspotOf,
  IssueDismissal,
  kindsOf,
} from '../models/finding.model';

type QueryParams = Record<string, string | number | boolean | readonly string[]>;

/** The findings endpoint's query parameters for a filter; what is not filtered is left out. */
function findingParams(filter: FindingFilter): QueryParams {
  const {
    severity,
    ruleId,
    newOnly,
    existingOnly,
    dismissed,
    blocking,
    page,
    kinds,
    hotspot,
    codeSmell,
    q,
    sort,
    groupBy,
    group,
    pageSize,
  } = filter;
  const params: QueryParams = {
    page,
    pageSize: pageSize ?? AnalysesService.findingsPageSize,
  };
  if (groupBy && groupBy !== 'none') params['groupBy'] = groupBy;
  if (group !== undefined) params['group'] = group;
  if (q) params['q'] = q;
  if (sort) params['sort'] = sort;
  if (severity) params['severity'] = severity;
  if (kinds?.length) params['kind'] = kinds;
  if (hotspot !== undefined) params['hotspot'] = hotspot;
  if (codeSmell !== undefined) params['codeSmell'] = codeSmell;
  if (ruleId) params['ruleId'] = ruleId;
  if (newOnly) params['newOnly'] = true;
  if (existingOnly) params['existingOnly'] = true;
  if (blocking) params['blocking'] = true;
  if (dismissed !== 'show') params['dismissed'] = dismissed === 'only';
  return params;
}

/**
 * Reads for the analyses feature, and dismissing findings. Read methods return `httpResource`s,
 * so call them from an injection context (a component field initializer); requests follow the
 * signals passed in.
 */
@Injectable({ providedIn: 'root' })
export class AnalysesService {
  private readonly api = inject(ApiService);
  private readonly live = inject(LiveUpdatesService);

  static readonly findingsPageSize = 50;
  static readonly coveragePageSize = 50;

  analysis(id: Signal<string | undefined>) {
    return this.live.keepFresh(
      httpResource<AnalysisDetail>(() => {
        const analysisId = id();
        return analysisId ? this.api.url(`/analyses/${encodeURIComponent(analysisId)}`) : undefined;
      }),
    );
  }

  findings(
    id: Signal<string | undefined>,
    filter: Signal<FindingFilter>,
    scope: FindingScope = 'analysis',
  ) {
    return this.live.keepFresh(
      httpResource<FindingsPage>(() => {
        const analysisId = id();
        if (!analysisId) {
          return undefined;
        }

        const params = findingParams(filter());
        if (scope === 'branch') params['scope'] = 'Branch';
        return {
          url: this.api.url(`/analyses/${encodeURIComponent(analysisId)}/findings`),
          params,
        };
      }),
    );
  }

  /**
   * Findings of the baseline that the analysis no longer reports; they belong to the baseline analysis.
   * With a `category`, only those of it, as the panels count them.
   */
  fixed(
    id: Signal<string | undefined>,
    page: Signal<number>,
    category?: Signal<FindingCategory | undefined>,
  ) {
    return this.live.keepFresh(
      httpResource<PagedResult<FindingItem>>(() => {
        const analysisId = id();
        if (!analysisId) {
          return undefined;
        }

        const params: Record<string, string | number | boolean | readonly string[]> = {
          page: page(),
          pageSize: AnalysesService.findingsPageSize,
        };
        const only = category?.();
        if (only) {
          params['kind'] = kindsOf(only);
          const hotspot = hotspotOf(only);
          const codeSmell = codeSmellOf(only);
          if (hotspot !== undefined) params['hotspot'] = hotspot;
          if (codeSmell !== undefined) params['codeSmell'] = codeSmell;
        }
        return { url: this.api.url(`/analyses/${encodeURIComponent(analysisId)}/fixed`), params };
      }),
    );
  }

  finding(analysisId: Signal<string | undefined>, findingId: Signal<string | undefined>) {
    return this.live.keepFresh(
      httpResource<FindingDetail>(() => {
        const analysis = analysisId();
        const finding = findingId();
        return analysis && finding
          ? this.api.url(
              `/analyses/${encodeURIComponent(analysis)}/findings/${encodeURIComponent(finding)}`,
            )
          : undefined;
      }),
    );
  }

  /** Where a finding is in a list of the analysis, and the findings before and after it (ADR 0083). */
  neighbours(
    analysisId: Signal<string | undefined>,
    findingId: Signal<string>,
    filter: Signal<FindingFilter>,
    scope: Signal<FindingScope>,
  ) {
    return this.live.keepFresh(
      httpResource<FindingNeighbours>(() => {
        const analysis = analysisId();
        if (!analysis) return undefined;
        const { page: _, pageSize: __, ...params } = findingParams(filter());
        if (scope() === 'branch') params['scope'] = 'Branch';
        return {
          url: this.api.url(
            `/analyses/${encodeURIComponent(analysis)}/findings/${encodeURIComponent(findingId())}/neighbours`,
          ),
          params,
        };
      }),
    );
  }

  /** A finding of the baseline that the analysis fixed, with the code before and after the fix. */
  fixedFinding(analysisId: Signal<string | undefined>, findingId: Signal<string | undefined>) {
    return this.live.keepFresh(
      httpResource<FixedFindingDetail>(() => {
        const analysis = analysisId();
        const finding = findingId();
        return analysis && finding
          ? this.api.url(
              `/analyses/${encodeURIComponent(analysis)}/fixed/${encodeURIComponent(finding)}`,
            )
          : undefined;
      }),
    );
  }

  /** The analysis's coverage totals and a page of its files (ADR 0051). */
  coverage(id: Signal<string | undefined>, filter: Signal<CoverageFilter>) {
    return this.live.keepFresh(
      httpResource<CoverageFilesPage>(() => {
        const analysisId = id();
        if (!analysisId) {
          return undefined;
        }

        const { file, newOnly, sort, page } = filter();
        const params: Record<string, string | number | boolean> = {
          sort,
          page,
          pageSize: AnalysesService.coveragePageSize,
        };
        if (file) params['path'] = file;
        if (newOnly) params['newOnly'] = true;
        return {
          url: this.api.url(`/analyses/${encodeURIComponent(analysisId)}/coverage`),
          params,
        };
      }),
    );
  }

  /** The analysis's coupling and cohesion architecture metrics. */
  architecture(id: Signal<string | undefined>, filter: Signal<ArchitectureFilter>) {
    return this.live.keepFresh(
      httpResource<ArchitectureMetricsResponse>(() => {
        const analysisId = id();
        if (!analysisId) {
          return undefined;
        }

        const { q, language, sort, page } = filter();
        const params: Record<string, string | number | boolean> = {
          sort,
          page,
          pageSize: AnalysesService.coveragePageSize,
        };
        if (q) params['q'] = q;
        if (language) params['language'] = language;
        return {
          url: this.api.url(`/analyses/${encodeURIComponent(analysisId)}/architecture`),
          params,
        };
      }),
    );
  }

  /** Full module/type nodes and dependency edges for D3 architecture diagrams. */
  architectureGraph(id: Signal<string | undefined>, language?: Signal<string | undefined>) {
    return this.live.keepFresh(
      httpResource<ArchitectureGraphResponse>(() => {
        const analysisId = id();
        if (!analysisId) {
          return undefined;
        }

        const lang = language?.();
        const params: Record<string, string> = {};
        if (lang) params['language'] = lang;
        return {
          url: this.api.url(`/analyses/${encodeURIComponent(analysisId)}/architecture/graph`),
          params,
        };
      }),
    );
  }

  /** One file's coverable lines in the analysis; undefined path loads nothing. */
  coverageFile(id: Signal<string | undefined>, path: Signal<string | undefined>) {
    return this.live.keepFresh(
      httpResource<CoverageFileDetail>(() => {
        const analysisId = id();
        const file = path();
        return analysisId && file
          ? {
              url: this.api.url(`/analyses/${encodeURIComponent(analysisId)}/coverage/file`),
              params: { path: file },
            }
          : undefined;
      }),
    );
  }

  /** Dismisses the issues of findings of the analysis, all or none; resolves to their dismissal. */
  dismiss(
    analysisId: string,
    findingIds: readonly number[],
    reason: DismissalReason,
    comment: string,
  ): Promise<IssueDismissal> {
    const dismissal = { reason, comment: comment.trim() || null };
    return firstValueFrom(
      findingIds.length === 1
        ? this.api.put<IssueDismissal>(this.dismissalPath(analysisId, findingIds[0]), dismissal)
        : this.api.put<IssueDismissal>(
            `/analyses/${encodeURIComponent(analysisId)}/findings/dismissals`,
            { ...dismissal, findingIds },
          ),
    );
  }

  /** Reopens the finding's issue: open again, or fixed if the branch's latest scan no longer reports it. */
  reopen(analysisId: string, findingId: number): Promise<void> {
    return firstValueFrom(this.api.delete<void>(this.dismissalPath(analysisId, findingId)));
  }

  private dismissalPath(analysisId: string, findingId: number): string {
    return `/analyses/${encodeURIComponent(analysisId)}/findings/${findingId}/dismissal`;
  }
}
