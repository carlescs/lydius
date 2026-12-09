import { ChangeDetectionStrategy, Component, effect, inject, input } from '@angular/core';
import { IsActiveMatchOptions, Router, RouterLink } from '@angular/router';
import { IconName } from '../../../../components/icon/icon.component';
import { SidebarService } from '../../../../services/sidebar.service';
import { ProjectsService } from '../../services/projects.service';
import { ProjectQualityGateComponent } from '../project-quality-gate/project-quality-gate.component';
import { ProjectRulesComponent } from '../project-rules/project-rules.component';
import { ProjectSettingsComponent } from '../project-settings/project-settings.component';

export type ProjectSettingsSection = 'general' | 'rules' | 'quality-gate';

interface SectionLink {
  readonly id: ProjectSettingsSection;
  readonly label: string;
  readonly icon: IconName;
}

const EXACT_ACTIVE: IsActiveMatchOptions = {
  paths: 'exact',
  queryParams: 'ignored',
  matrixParams: 'ignored',
  fragment: 'ignored',
};

/**
 * `/settings/projects/:projectId[/rules|/quality-gate]`: a project's settings, General (name,
 * repository, main branch, CI token, deletion), Rules (which rules run) and Quality gate (pass/fail
 * conditions). The sections are a menu in the sidebar, over the settings' menu (ADR 0046). Admins only.
 */
@Component({
  selector: 'app-project-settings-page',
  imports: [
    RouterLink,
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
  /** Route data; General when missing. */
  readonly section = input<ProjectSettingsSection>('general');

  private readonly sections: readonly SectionLink[] = [
    { id: 'general', label: 'General', icon: 'settings' },
    { id: 'rules', label: 'Rules', icon: 'shield' },
    { id: 'quality-gate', label: 'Quality gate', icon: 'check-circle' },
  ];

  protected readonly project = inject(ProjectsService).project(this.projectId);

  constructor() {
    const sidebar = inject(SidebarService);
    effect(() => {
      const detail = this.project.value();
      if (!detail) return;
      const base = ['/settings/projects', detail.id];
      sidebar.setMenu({
        scope: this.router.createUrlTree(base).toString(),
        title: detail.name,
        icon: 'folder',
        items: this.sections.map((section) => ({
          label: section.label,
          icon: section.icon,
          link: section.id === 'general' ? base : [...base, section.id],
          activeOptions: EXACT_ACTIVE,
        })),
      });
    });
  }

  protected onDeleted(): void {
    void this.router.navigateByUrl('/settings/projects');
  }
}
