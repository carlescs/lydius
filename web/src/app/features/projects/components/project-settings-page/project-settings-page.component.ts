import { ChangeDetectionStrategy, Component, effect, inject, input } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { pageTitle } from '../../../../services/page-title';
import { SidebarService } from '../../../../services/sidebar.service';
import { projectSettingsMenuScope } from '../../project-menus';
import { ProjectsService } from '../../services/projects.service';
import { ProjectExclusionsComponent } from '../project-exclusions/project-exclusions.component';
import { ProjectQualityGateComponent } from '../project-quality-gate/project-quality-gate.component';
import { ProjectRulesComponent } from '../project-rules/project-rules.component';
import { ProjectSettingsComponent } from '../project-settings/project-settings.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';

export type ProjectSettingsSection = 'general' | 'rules' | 'quality-gate' | 'exclusions';

const SECTION_NAMES: Record<ProjectSettingsSection, string> = {
  general: 'Settings',
  rules: 'Rules',
  'quality-gate': 'Quality gate',
  exclusions: 'Exclusions',
};

/**
 * `/settings/projects/:projectId[/rules|/quality-gate|/exclusions]`: a project's settings, General
 * (name, repository, main branch, CI token, deletion), Rules (which rules run), Quality gate
 * (pass/fail conditions) and Exclusions (paths left out of the analysis or of coverage; ADR 0060). The sections are a menu in the sidebar, over the settings' menu, declared by the
 * route (`projectSettingsMenu`; ADR 0046); this page names it with the project's name. Admins only.
 */
@Component({
  selector: 'app-project-settings-page',
  imports: [
    PageHeaderComponent,
    SkeletonComponent,
    LoadErrorComponent,
    RouterLink,
    ProjectSettingsComponent,
    ProjectRulesComponent,
    ProjectQualityGateComponent,
    ProjectExclusionsComponent,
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

  protected readonly project = inject(ProjectsService).project(this.projectId);
  private readonly tabTitle = pageTitle(this.project, (p) => [
    SECTION_NAMES[this.section()],
    p.name,
  ]);

  constructor() {
    const sidebar = inject(SidebarService);
    effect(() => {
      const detail = this.project.value();
      if (detail) {
        sidebar.setTitle(projectSettingsMenuScope(this.router, detail.id), detail.name);
      }
    });
  }

  protected onDeleted(): void {
    void this.router.navigateByUrl('/settings/projects');
  }
}
