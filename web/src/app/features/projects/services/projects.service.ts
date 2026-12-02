import { httpResource } from '@angular/common/http';
import { inject, Injectable, Signal } from '@angular/core';
import { AnalysisSummary, PagedResult } from '../../../models/analysis.model';
import { ApiService } from '../../../services/api.service';
import { ProjectDetail, ProjectSummary } from '../models/project.model';

/**
 * Reads for the projects feature. Each method returns an `httpResource`, so call them from an
 * injection context (a component field initializer); requests follow the signals passed in.
 */
@Injectable({ providedIn: 'root' })
export class ProjectsService {
  private readonly api = inject(ApiService);

  static readonly historyPageSize = 20;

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
}
