import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { AuthService } from '../../../../services/auth.service';
import { ProjectToken } from '../../models/project.model';
import { ProjectsService } from '../../services/projects.service';
import { NewProjectFormComponent } from '../new-project-form/new-project-form.component';
import { ProjectTokenComponent } from '../project-token/project-token.component';

/** `/projects`: every project with its main branch's latest analysis. Admins also add projects here. */
@Component({
  selector: 'app-project-list-page',
  imports: [
    DatePipe,
    RouterLink,
    GateBadgeComponent,
    ShortShaPipe,
    NewProjectFormComponent,
    ProjectTokenComponent,
  ],
  templateUrl: './project-list-page.component.html',
  styleUrl: './project-list-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectListPageComponent {
  protected readonly projects = inject(ProjectsService).projects();
  protected readonly isAdmin = inject(AuthService).isAdmin;
  /** The token of the project just added, shown until dismissed. */
  protected readonly newToken = signal<ProjectToken | null>(null);

  protected reload(): void {
    this.projects.reload();
  }

  protected onCreated(token: ProjectToken): void {
    this.newToken.set(token);
    this.projects.reload();
  }
}
