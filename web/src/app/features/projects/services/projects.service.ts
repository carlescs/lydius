import { httpResource } from '@angular/common/http';
import { inject, Injectable, Signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AnalysisSummary, PagedResult } from '../../../models/analysis.model';
import { ApiService } from '../../../services/api.service';
import { LiveUpdatesService } from '../../../services/live-updates.service';
import { DependencyList } from '../models/dependency.model';
import {
  CreateProjectRequest,
  MergeRequestList,
  MergeRequestSummary,
  ProjectDetail,
  ProjectSettings,
  ProjectSummary,
  ProjectToken,
  TrendPoint,
  UpdateProjectRequest,
} from '../models/project.model';

/**
 * The projects feature. Reads return an `httpResource`, so call them from an injection context (a
 * component field initializer); requests follow the signals passed in. Changes go to
 * `/api/admin/projects` and need a signed-in admin.
 */
@Injectable({ providedIn: 'root' })
export class ProjectsService {
  private readonly api = inject(ApiService);
  private readonly live = inject(LiveUpdatesService);

  static readonly historyPageSize = 20;
  static readonly trendLength = 30;

  /** All projects, ordered by name, each with its latest main-branch analysis. */
  projects() {
    return this.live.keepFresh(
      httpResource<ProjectSummary[]>(() => this.api.url('/projects'), { defaultValue: [] }),
    );
  }

  /** One project with its branches. No request while `id` is empty. */
  project(
    id: Signal<string | undefined>,
    options?: {
      readonly branch?: Signal<string | undefined>;
      readonly includeAllBranches?: Signal<boolean>;
    },
  ) {
    return this.live.keepFresh(
      httpResource<ProjectDetail>(() => {
        const projectId = id();
        if (!projectId) return undefined;
        const url = this.api.url(`/projects/${encodeURIComponent(projectId)}`);
        const branch = options?.branch?.();
        const includeAll = options?.includeAllBranches?.();
        if (!branch && !includeAll) return { url };
        const params: Record<string, string | boolean> = {};
        if (branch) params['branch'] = branch;
        if (includeAll) params['includeAllBranches'] = true;
        return { url, params };
      }),
    );
  }

  /** Merge requests of a project, newest first. */
  mergeRequests(projectId: Signal<string | undefined>, includeAll?: Signal<boolean>) {
    return this.live.keepFresh(
      httpResource<MergeRequestList>(() => {
        const id = projectId();
        if (!id) return undefined;
        const url = this.api.url(`/projects/${encodeURIComponent(id)}/merge-requests`);
        return includeAll?.() ? { url, params: { includeAll: true } } : { url };
      }),
    );
  }

  /** Summary of a single merge request of a project. */
  mergeRequest(projectId: Signal<string | undefined>, mergeRequestId: Signal<string | undefined>) {
    return this.live.keepFresh(
      httpResource<MergeRequestSummary>(() => {
        const id = projectId();
        const mrId = mergeRequestId();
        return id && mrId
          ? this.api.url(
              `/projects/${encodeURIComponent(id)}/merge-requests/${encodeURIComponent(mrId)}`,
            )
          : undefined;
      }),
    );
  }

  /** Analyses of a merge request, newest first. */
  mergeRequestHistory(
    projectId: Signal<string | undefined>,
    mergeRequestId: Signal<string | undefined>,
    page: Signal<number>,
  ) {
    return this.live.keepFresh(
      httpResource<PagedResult<AnalysisSummary>>(() => {
        const id = projectId();
        const mrId = mergeRequestId();
        return id && mrId
          ? {
              url: this.api.url(
                `/projects/${encodeURIComponent(id)}/merge-requests/${encodeURIComponent(mrId)}/analyses`,
              ),
              params: { page: page(), pageSize: ProjectsService.historyPageSize },
            }
          : undefined;
      }),
    );
  }

  /** The latest analyses of a merge request, oldest first, with findings per severity. */
  mergeRequestTrend(
    projectId: Signal<string | undefined>,
    mergeRequestId: Signal<string | undefined>,
  ) {
    return this.live.keepFresh(
      httpResource<TrendPoint[]>(() => {
        const id = projectId();
        const mrId = mergeRequestId();
        return id && mrId
          ? {
              url: this.api.url(
                `/projects/${encodeURIComponent(id)}/merge-requests/${encodeURIComponent(mrId)}/trend`,
              ),
              params: { limit: ProjectsService.trendLength },
            }
          : undefined;
      }),
    );
  }

  /** Analyses of a branch, newest first. No request while `branchId` is empty. */
  branchHistory(branchId: Signal<string | undefined>, page: Signal<number>) {
    return this.live.keepFresh(
      httpResource<PagedResult<AnalysisSummary>>(() => {
        const id = branchId();
        return id
          ? {
              url: this.api.url(`/branches/${encodeURIComponent(id)}/analyses`),
              params: { page: page(), pageSize: ProjectsService.historyPageSize },
            }
          : undefined;
      }),
    );
  }

  /** The latest analyses of a branch, oldest first, with findings per severity: the issues chart. */
  branchTrend(branchId: Signal<string | undefined>) {
    return this.live.keepFresh(
      httpResource<TrendPoint[]>(() => {
        const id = branchId();
        return id
          ? {
              url: this.api.url(`/branches/${encodeURIComponent(id)}/trend`),
              params: { limit: ProjectsService.trendLength },
            }
          : undefined;
      }),
    );
  }

  /** All dependencies found by an analysis. No request while `analysisId` is empty. */
  dependencies(analysisId: Signal<string | undefined>) {
    return this.live.keepFresh(
      httpResource<DependencyList>(() => {
        const id = analysisId();
        return id ? this.api.url(`/analyses/${encodeURIComponent(id)}/dependencies`) : undefined;
      }),
    );
  }

  create(request: CreateProjectRequest): Promise<ProjectToken> {
    return firstValueFrom(this.api.post<ProjectToken>('/admin/projects', request));
  }

  update(id: string, request: UpdateProjectRequest): Promise<ProjectSettings> {
    return firstValueFrom(
      this.api.patch<ProjectSettings>(`/admin/projects/${encodeURIComponent(id)}`, request),
    );
  }

  /** Issues a new CI token; the old one stops working at once. */
  rotateToken(id: string): Promise<ProjectToken> {
    return firstValueFrom(
      this.api.post<ProjectToken>(`/admin/projects/${encodeURIComponent(id)}/token`, {}),
    );
  }

  /** Deletes the project with all its branches, analyses and issues. */
  delete(id: string): Promise<void> {
    return firstValueFrom(this.api.delete<void>(`/admin/projects/${encodeURIComponent(id)}`));
  }
}
