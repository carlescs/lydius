import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { AuthService } from '../../../../services/auth.service';
import { ProjectsService } from '../../services/projects.service';

/**
 * `/projects`: every project with its main branch's latest analysis. Admins add and manage
 * projects under the settings (`/settings/projects`).
 */
@Component({
  selector: 'app-project-list-page',
  imports: [DatePipe, RouterLink, GateBadgeComponent, IconComponent, ShortShaPipe],
  templateUrl: './project-list-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectListPageComponent {
  protected readonly projects = inject(ProjectsService).projects();
  protected readonly isAdmin = inject(AuthService).isAdmin;

  protected reload(): void {
    this.projects.reload();
  }
}
