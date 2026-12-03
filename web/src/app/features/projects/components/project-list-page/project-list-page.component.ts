import { DatePipe } from '@angular/common';
import { Dialog } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { AuthService } from '../../../../services/auth.service';
import { ProjectsService } from '../../services/projects.service';
import { NewProjectDialogComponent } from '../new-project-dialog/new-project-dialog.component';
import { ProjectTokenDialogComponent } from '../project-token-dialog/project-token-dialog.component';

/** `/projects`: every project with its main branch's latest analysis. Admins also add projects here. */
@Component({
  selector: 'app-project-list-page',
  imports: [DatePipe, RouterLink, GateBadgeComponent, IconComponent, ShortShaPipe],
  templateUrl: './project-list-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectListPageComponent {
  protected readonly projects = inject(ProjectsService).projects();
  protected readonly isAdmin = inject(AuthService).isAdmin;
  private readonly dialog = inject(Dialog);

  protected reload(): void {
    this.projects.reload();
  }

  /** Adds a project in a dialog, then shows its CI token once. */
  protected async add(): Promise<void> {
    const token = await NewProjectDialogComponent.show(this.dialog);
    if (token) {
      this.projects.reload();
      await ProjectTokenDialogComponent.show(this.dialog, token);
    }
  }
}
