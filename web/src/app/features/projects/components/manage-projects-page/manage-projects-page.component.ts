import { Dialog } from '@angular/cdk/dialog';
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IconComponent } from '../../../../components/icon/icon.component';
import { ProjectsService } from '../../services/projects.service';
import { NewProjectDialogComponent } from '../new-project-dialog/new-project-dialog.component';
import { ProjectTokenDialogComponent } from '../project-token-dialog/project-token-dialog.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';

/** `/settings/projects`: admins add projects and open each one's settings. */
@Component({
  selector: 'app-manage-projects-page',
  imports: [
    PageHeaderComponent,
    SkeletonComponent,
    LoadErrorComponent,
    DatePipe,
    RouterLink,
    IconComponent,
  ],
  templateUrl: './manage-projects-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManageProjectsPageComponent {
  protected readonly projects = inject(ProjectsService).projects();
  private readonly dialog = inject(Dialog);

  /** Adds a project in a dialog, then shows its CI token once. */
  protected async add(): Promise<void> {
    const token = await NewProjectDialogComponent.show(this.dialog);
    if (token) {
      this.projects.reload();
      await ProjectTokenDialogComponent.show(this.dialog, token);
    }
  }
}
