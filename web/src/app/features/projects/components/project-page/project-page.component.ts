import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  numberAttribute,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { PagerComponent } from '../../../../components/pager/pager.component';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { ProjectsService } from '../../services/projects.service';
import { ProjectHeaderComponent } from '../project-header/project-header.component';

/**
 * `/projects/:projectId?branch=<name>&page=<n>`: the analyses tab of a project, with the latest
 * analysis of a branch and the branch's history.
 */
@Component({
  selector: 'app-project-page',
  imports: [
    DatePipe,
    RouterLink,
    GateBadgeComponent,
    PagerComponent,
    ShortShaPipe,
    ProjectHeaderComponent,
  ],
  templateUrl: './project-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectPageComponent {
  private readonly router = inject(Router);
  private readonly service = inject(ProjectsService);

  /** Route parameter. */
  readonly projectId = input.required<string>();
  /** Query parameter: branch name. Defaults to the main branch. */
  readonly branch = input<string | undefined>();
  /** Query parameter: history page, from 1. */
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, numberAttribute(v, 1)) });

  protected readonly project = this.service.project(this.projectId);

  protected readonly selectedBranch = computed(() => {
    const branches = this.project.value()?.branches ?? [];
    const wanted = this.branch();
    return (wanted ? branches.find((b) => b.name === wanted) : undefined) ?? branches[0];
  });

  protected readonly history = this.service.branchHistory(
    computed(() => this.selectedBranch()?.id),
    this.page,
  );

  protected selectBranch(name: string): void {
    void this.router.navigate([], {
      queryParams: { branch: name, page: null },
      queryParamsHandling: 'merge',
    });
  }

  protected goToPage(page: number): void {
    void this.router.navigate([], {
      queryParams: { page: page > 1 ? page : null },
      queryParamsHandling: 'merge',
    });
  }
}
