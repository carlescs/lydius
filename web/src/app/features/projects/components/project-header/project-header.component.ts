import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
} from '@angular/core';
import { IsActiveMatchOptions, Router, RouterLink } from '@angular/router';
import { IconComponent, IconName } from '../../../../components/icon/icon.component';
import { AuthService } from '../../../../services/auth.service';
import { SidebarService } from '../../../../services/sidebar.service';
import { BranchSummary, ProjectDetail } from '../../models/project.model';

/** One of a project's pages, an entry of its menu in the sidebar. */
interface ProjectPage {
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
 * The top of a project's pages: breadcrumb, name, branch picker and settings link (admins). It also
 * gives the sidebar the project's menu (analyses, issues, merge requests, dependencies; ADR 0046),
 * whose branch-scoped entries keep the selected branch.
 */
@Component({
  selector: 'app-project-header',
  imports: [RouterLink, IconComponent],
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

  private readonly pages: readonly ProjectPage[] = [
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
  private readonly branchParams = computed(() => {
    const branch = this.selectedBranch();
    return { branch: branch && !branch.isMain ? branch.name : null };
  });

  constructor() {
    const router = inject(Router);
    const sidebar = inject(SidebarService);
    effect(() => {
      const detail = this.project();
      const branchParams = this.branchParams();
      sidebar.setMenu({
        scope: router.createUrlTree(['/projects', detail.id]).toString(),
        title: detail.name,
        icon: 'folder',
        items: this.pages.map((page) => ({
          label: page.label,
          icon: page.icon,
          link: page.path ? ['/projects', detail.id, page.path] : ['/projects', detail.id],
          queryParams: page.path === 'merge-requests' ? null : branchParams,
          activeOptions: page.activeOptions,
        })),
      });
    });
  }
}
