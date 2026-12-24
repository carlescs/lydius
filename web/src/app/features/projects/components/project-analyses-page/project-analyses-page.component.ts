import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { createInfiniteList } from '../../../../components/virtual-scroll/infinite-list';
import { InfiniteScrollFooterComponent } from '../../../../components/virtual-scroll/infinite-scroll-footer.component';
import { pageTitle } from '../../../../services/page-title';
import { ProjectsService } from '../../services/projects.service';
import { AnalysisHistoryComponent } from '../analysis-history/analysis-history.component';
import { ProjectHeaderComponent } from '../project-header/project-header.component';
import { ProjectLoadErrorComponent } from '../project-load-error/project-load-error.component';

/** `/projects/:projectId/analyses?branch=<name>&allBranches=true`: every analysis of a branch (ADR 0084). */
@Component({
  selector: 'app-project-analyses-page',
  imports: [
    RouterLink,
    LoadErrorComponent,
    SkeletonComponent,
    InfiniteScrollFooterComponent,
    AnalysisHistoryComponent,
    ProjectHeaderComponent,
    ProjectLoadErrorComponent,
  ],
  templateUrl: './project-analyses-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectAnalysesPageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(ProjectsService);

  /** Route parameter. */
  readonly projectId = input.required<string>();
  /** Query parameter: branch name. Defaults to the main branch. */
  readonly branch = input<string | undefined>();
  /** Query parameter: show branches outside the project's active day window. */
  readonly allBranches = input(false, { transform: booleanAttribute });

  protected readonly project = this.service.project(this.projectId, {
    branch: this.branch,
    includeAllBranches: this.allBranches,
  });
  private readonly tabTitle = pageTitle(this.project, (p) => ['Analyses', p.name]);

  protected readonly selectedBranch = computed(() => {
    // value() throws while the project is in an error state.
    const branches = this.project.hasValue() ? this.project.value().branches : [];
    const wanted = this.branch();
    return (wanted ? branches.find((b) => b.name === wanted) : undefined) ?? branches[0];
  });

  protected readonly history = createInfiniteList(
    (page) =>
      this.service.branchHistory(
        computed(() => this.selectedBranch()?.id),
        page,
      ),
    {
      enabled: computed(() => !!this.selectedBranch()?.id),
      resetKey: computed(() => this.selectedBranch()?.id ?? ''),
    },
  );

  protected selectBranch(name: string): void {
    void this.router.navigate([], { queryParams: { branch: name }, queryParamsHandling: 'merge' });
  }

  protected toggleAllBranches(includeAll: boolean): void {
    void this.router.navigate([], {
      queryParams: { allBranches: includeAll ? true : null },
      queryParamsHandling: 'merge',
    });
  }
}
