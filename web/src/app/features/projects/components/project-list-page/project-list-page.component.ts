import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { GateBadgeComponent } from '../../../../components/gate-badge/gate-badge.component';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { ProjectsService } from '../../services/projects.service';

@Component({
  selector: 'app-project-list-page',
  imports: [DatePipe, RouterLink, GateBadgeComponent, ShortShaPipe],
  templateUrl: './project-list-page.component.html',
  styleUrl: './project-list-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectListPageComponent {
  protected readonly projects = inject(ProjectsService).projects();

  protected reload(): void {
    this.projects.reload();
  }
}
