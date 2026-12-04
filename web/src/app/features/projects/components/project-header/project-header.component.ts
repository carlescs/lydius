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
}

/**
 * The top of a project's pages: breadcrumb, name, branch picker, settings link (admins), and the
 * tabs (analyses, dependencies). The tabs keep the selected branch.
 */
@Component({
  selector: 'app-project-header',
  imports: [RouterLink, RouterLinkActive, IconComponent],
  templateUrl: './project-header.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectHeaderComponent {
  readonly project = input.required<ProjectDetail>();
  readonly selectedBranch = input<BranchSummary | undefined>();
  readonly branchChange = output<string>();

  protected readonly isAdmin = inject(AuthService).isAdmin;

  protected readonly tabs: readonly ProjectTab[] = [
    { label: 'Analyses', path: '', icon: 'clock' },
    { label: 'Dependencies', path: 'dependencies', icon: 'package' },
  ];

  /** A tab is active on its own path, whatever the query string holds. */
  protected readonly activeOptions: IsActiveMatchOptions = {
    paths: 'exact',
    queryParams: 'ignored',
    matrixParams: 'ignored',
    fragment: 'ignored',
  };

  /** The main branch is the default, so it stays out of the URL. */
  protected readonly branchParams = computed(() => {
    const branch = this.selectedBranch();
    return { branch: branch && !branch.isMain ? branch.name : null };
  });
}
