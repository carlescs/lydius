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
import { AuthService } from '../../../../services/auth.service';
import { ProjectsService } from '../../services/projects.service';
import { ProjectSettingsComponent } from '../project-settings/project-settings.component';

/**
 * `/projects/:projectId?branch=<name>&page=<n>`: a project's branches and one branch's history.
 * Admins also change the project's settings, token and existence here.
 */
@Component({
  selector: 'app-project-page',
  imports: [
    DatePipe,
    RouterLink,
    GateBadgeComponent,
    PagerComponent,
    ShortShaPipe,
    ProjectSettingsComponent,
  ],
  templateUrl: './project-page.component.html',
  styleUrl: './project-page.component.scss',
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
  protected readonly isAdmin = inject(AuthService).isAdmin;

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

  protected onDeleted(): void {
    void this.router.navigateByUrl('/projects');
  }
}
