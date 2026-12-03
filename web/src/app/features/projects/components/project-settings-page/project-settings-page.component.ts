import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ProjectsService } from '../../services/projects.service';
import { ProjectSettingsComponent } from '../project-settings/project-settings.component';

/** `/settings/projects/:projectId`: a project's settings, CI token and deletion. Admins only. */
@Component({
  selector: 'app-project-settings-page',
  imports: [RouterLink, ProjectSettingsComponent],
  templateUrl: './project-settings-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectSettingsPageComponent {
  private readonly router = inject(Router);

  /** Route parameter. */
  readonly projectId = input.required<string>();

  protected readonly project = inject(ProjectsService).project(this.projectId);

  protected onDeleted(): void {
    void this.router.navigateByUrl('/settings/projects');
  }
}
