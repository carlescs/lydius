import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { IconComponent, IconName } from '../../../../components/icon/icon.component';
import { ProjectsService } from '../../services/projects.service';
import { ProjectQualityGateComponent } from '../project-quality-gate/project-quality-gate.component';
import { ProjectRulesComponent } from '../project-rules/project-rules.component';
import { ProjectSettingsComponent } from '../project-settings/project-settings.component';

type ProjectSettingsTab = 'general' | 'rules' | 'quality-gate';

interface TabLink {
  readonly id: ProjectSettingsTab;
  readonly label: string;
  readonly icon: IconName;
}

/**
 * `/settings/projects/:projectId?tab=…`: a project's settings in tabs, General (name, repository, main
 * branch, CI token, deletion), Rules (which rules run) and Quality gate (pass/fail conditions). Admins only.
 */
@Component({
  selector: 'app-project-settings-page',
  imports: [
    RouterLink,
    IconComponent,
    ProjectSettingsComponent,
    ProjectRulesComponent,
    ProjectQualityGateComponent,
  ],
  templateUrl: './project-settings-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectSettingsPageComponent {
  private readonly router = inject(Router);

  /** Route parameter. */
  readonly projectId = input.required<string>();
  /** Query parameter; General when missing or unknown. */
  readonly tab = input<string | undefined>();

  protected readonly tabs: readonly TabLink[] = [
    { id: 'general', label: 'General', icon: 'settings' },
    { id: 'rules', label: 'Rules', icon: 'shield' },
    { id: 'quality-gate', label: 'Quality gate', icon: 'check-circle' },
  ];
  protected readonly currentTab = computed<ProjectSettingsTab>(() => {
    const tab = this.tab();
    if (tab === 'rules' || tab === 'quality-gate') {
      return tab;
    }
    return 'general';
  });

  protected readonly project = inject(ProjectsService).project(this.projectId);

  protected onDeleted(): void {
    void this.router.navigateByUrl('/settings/projects');
  }
}
