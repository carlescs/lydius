import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { IsActiveMatchOptions, RouterLink, RouterLinkActive } from '@angular/router';
import { IconComponent, IconName } from '../../../../components/icon/icon.component';
import { AuthService } from '../../../../services/auth.service';
import { BranchSummary, ProjectDetail } from '../../models/project.model';

/** A tab of a project's pages. */
interface ProjectTab {
  readonly label: string;
  /** Path below `/projects/:projectId`; empty for the analyses. */
  readonly path: string;
  readonly icon: IconName;
  readonly activeOptions: IsActiveMatchOptions;
}

const EXACT_ACTIVE: IsActiveMatchOptions = {
  paths: 'exact',
  queryParams: 'ignored',
  matrixParams: 'ignored',
  fragment: 'ignored',
};

const SUBSET_ACTIVE: IsActiveMatchOptions = {
  paths: 'subset',
  queryParams: 'ignored',
  matrixParams: 'ignored',
  fragment: 'ignored',
};

/**
 * The top of a project's pages: breadcrumb, name, branch picker, settings link (admins), and the
 * tabs (analyses, issues, merge requests, dependencies). The branch-scoped tabs keep the selected branch.
 */
@Component({
  selector: 'app-project-header',
  imports: [NgTemplateOutlet, RouterLink, RouterLinkActive, IconComponent],
  templateUrl: './project-header.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectHeaderComponent {
  readonly project = input.required<ProjectDetail>();
  readonly selectedBranch = input<BranchSummary | undefined>();
  readonly showBranchPicker = input(true);
  readonly includeAllBranches = input(false);
  readonly branchChange = output<string>();
  readonly includeAllBranchesChange = output<boolean>();

  protected readonly isAdmin = inject(AuthService).isAdmin;

  protected readonly tabs: readonly ProjectTab[] = [
    { label: 'Analyses', path: '', icon: 'clock', activeOptions: EXACT_ACTIVE },
    { label: 'Issues', path: 'issues', icon: 'warning', activeOptions: EXACT_ACTIVE },
    {
      label: 'Merge requests',
      path: 'merge-requests',
      icon: 'git-pull-request',
      activeOptions: SUBSET_ACTIVE,
    },
    { label: 'Dependencies', path: 'dependencies', icon: 'package', activeOptions: EXACT_ACTIVE },
  ];

  protected readonly hiddenBranchCount = computed(() => {
    const detail = this.project();
    return Math.max(
      0,
      (detail.totalBranchCount ?? detail.branches.length) - detail.branches.length,
    );
  });

  protected readonly showOlderToggle = computed(
    () => this.hiddenBranchCount() > 0 || this.includeAllBranches(),
  );

  /** The main branch is the default, so it stays out of the URL. */
  protected readonly branchParams = computed(() => {
    const branch = this.selectedBranch();
    return { branch: branch && !branch.isMain ? branch.name : null };
  });
}
