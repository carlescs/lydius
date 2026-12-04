import { httpResource } from '@angular/common/http';
import { inject, Injectable, Signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AnalysisSummary, PagedResult } from '../../../models/analysis.model';
import { ApiService } from '../../../services/api.service';
import { DependencyList } from '../models/dependency.model';
import {
  CreateProjectRequest,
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

  static readonly historyPageSize = 20;
  static readonly trendLength = 30;

  /** All projects, ordered by name, each with its latest main-branch analysis. */
  projects() {
    return httpResource<ProjectSummary[]>(() => this.api.url('/projects'), { defaultValue: [] });
  }

  /** One project with its branches. No request while `id` is empty. */
  project(id: Signal<string | undefined>) {
    return httpResource<ProjectDetail>(() => {
      const projectId = id();
      return projectId ? this.api.url(`/projects/${encodeURIComponent(projectId)}`) : undefined;
    });
  }

  /** Analyses of a branch, newest first. No request while `branchId` is empty. */
  branchHistory(branchId: Signal<string | undefined>, page: Signal<number>) {
    return httpResource<PagedResult<AnalysisSummary>>(() => {
      const id = branchId();
      return id
        ? {
            url: this.api.url(`/branches/${encodeURIComponent(id)}/analyses`),
            params: { page: page(), pageSize: ProjectsService.historyPageSize },
          }
        : undefined;
    });
  }

  /** The latest analyses of a branch, oldest first, with findings per severity: the issues chart. */
  branchTrend(branchId: Signal<string | undefined>) {
    return httpResource<TrendPoint[]>(() => {
      const id = branchId();
      return id
        ? {
            url: this.api.url(`/branches/${encodeURIComponent(id)}/trend`),
            params: { limit: ProjectsService.trendLength },
          }
        : undefined;
    });
  }

  /** All dependencies found by an analysis. No request while `analysisId` is empty. */
  dependencies(analysisId: Signal<string | undefined>) {
    return httpResource<DependencyList>(() => {
      const id = analysisId();
      return id ? this.api.url(`/analyses/${encodeURIComponent(id)}/dependencies`) : undefined;
    });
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
