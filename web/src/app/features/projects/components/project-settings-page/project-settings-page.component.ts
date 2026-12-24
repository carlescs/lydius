import { ChangeDetectionStrategy, Component, computed, effect, inject, input } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { pageTitle } from '../../../../services/page-title';
import { UnsavedChangesService } from '../../../../services/unsaved-changes.service';
import { SidebarService } from '../../../../services/sidebar.service';
import { RuleFilterChange } from '../../../rules/components/rule-toolbar/rule-toolbar.component';
import { toRuleFilter } from '../../../rules/models/rule-filter';
import { projectSettingsMenuScope } from '../../project-menus';
import { ProjectsService } from '../../services/projects.service';
import { ProjectExclusionsComponent } from '../project-exclusions/project-exclusions.component';
import { ProjectQualityGateComponent } from '../project-quality-gate/project-quality-gate.component';
import { ProjectRulesComponent } from '../project-rules/project-rules.component';
import { ProjectSettingsComponent } from '../project-settings/project-settings.component';
import { ProjectLoadErrorComponent } from '../project-load-error/project-load-error.component';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';

export type ProjectSettingsSection = 'general' | 'rules' | 'quality-gate' | 'exclusions';

const SECTION_NAMES: Record<ProjectSettingsSection, string> = {
  general: 'General',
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
    ProjectLoadErrorComponent,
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
  readonly section = input<ProjectSettingsSection | undefined>();

  /** Query parameters: the filters of the Rules section. */
  readonly q = input<string | undefined>();
  readonly plugin = input<string | undefined>();
  readonly type = input<string | undefined>();
  readonly status = input<string | undefined>();
  readonly severity = input<string | undefined>();
  readonly changed = input<string | undefined>();

  protected readonly ruleFilter = computed(() =>
    toRuleFilter({
      q: this.q(),
      plugin: this.plugin(),
      type: this.type(),
      status: this.status(),
      severity: this.severity(),
      changed: this.changed(),
    }),
  );

  /** The router sets inputs that a route has no data for to undefined, so a default would be lost. */
  private readonly sectionOrGeneral = computed(() => this.section() ?? 'general');

  protected readonly heading = computed(() => SECTION_NAMES[this.sectionOrGeneral()]);
  private readonly unsaved = inject(UnsavedChangesService);
  protected readonly project = inject(ProjectsService).project(this.projectId);
  private readonly tabTitle = pageTitle(this.project, (p) => [
    this.sectionOrGeneral() === 'general' ? 'Settings' : this.heading(),
    p.name,
  ]);

  constructor() {
    const sidebar = inject(SidebarService);
    effect(() => {
      // `value()` throws while the project could not be loaded.
      if (this.project.hasValue()) {
        const detail = this.project.value();
        sidebar.setTitle(projectSettingsMenuScope(this.router, detail.id), detail.name);
      }
    });
  }

  protected setRuleFilter(queryParams: RuleFilterChange): void {
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge' });
  }

  protected onDeleted(): void {
    // Whatever was being edited is gone with the project.
    this.unsaved.forget();
    void this.router.navigateByUrl('/settings/projects');
  }
}
