import { DatePipe } from '@angular/common';
import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { ProjectsService } from '../../services/projects.service';
import { ProjectHeaderComponent } from '../project-header/project-header.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';

/**
 * `/projects/:projectId/merge-requests?all=true`: lists the merge/pull requests analyzed for a
 * project, filtered to the project's active day window unless `all` is true.
 */
@Component({
  selector: 'app-merge-requests-page',
  imports: [
    SkeletonComponent,
    LoadErrorComponent,
    DatePipe,
    RouterLink,
    GateBadgeComponent,
    IconComponent,
    ProjectHeaderComponent,
  ],
  templateUrl: './merge-requests-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MergeRequestsPageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(ProjectsService);

  /** Route parameter. */
  readonly projectId = input.required<string>();
  /** Query parameter: include merge requests outside the active day window. */
  readonly all = input(false, { transform: booleanAttribute });

  protected readonly project = this.service.project(this.projectId);
  protected readonly mergeRequests = this.service.mergeRequests(this.projectId, this.all);

  protected readonly hiddenCount = computed(() => {
    const result = this.mergeRequests.value();
    return result ? Math.max(0, result.totalCount - result.items.length) : 0;
  });

  protected readonly showOlderToggle = computed(() => this.hiddenCount() > 0 || this.all());

  protected toggleOlder(includeAll: boolean): void {
    void this.router.navigate([], {
      queryParams: { all: includeAll ? true : null },
      queryParamsHandling: 'merge',
    });
  }
}
