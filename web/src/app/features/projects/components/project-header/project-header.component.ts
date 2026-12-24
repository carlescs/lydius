import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { IconComponent } from '../../../../components/icon/icon.component';
import { AuthService } from '../../../../services/auth.service';
import { SidebarService } from '../../../../services/sidebar.service';
import { branchLabel, BranchSummary, ProjectDetail } from '../../models/project.model';
import { projectMenuScope } from '../../project-menus';

/**
 * The top of a project's pages: breadcrumb, heading, branch picker and settings link (admins). It also
 * names the project's menu in the sidebar, which the route declares (`projectMenu`; ADR 0046).
 */
@Component({
  selector: 'app-project-header',
  imports: [RouterLink, IconComponent],
  templateUrl: './project-header.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectHeaderComponent {
  readonly project = input.required<ProjectDetail>();
  /** The page within the project ("Issues"), as the heading; the project's name when left out. */
  readonly section = input('');
  readonly selectedBranch = input<BranchSummary | undefined>();
  readonly showBranchPicker = input(true);
  readonly includeAllBranches = input(false);
  readonly branchChange = output<string>();
  readonly includeAllBranchesChange = output<boolean>();

  protected readonly branchLabel = branchLabel;
  protected readonly isAdmin = inject(AuthService).isAdmin;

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

  constructor() {
    const [router, sidebar] = [inject(Router), inject(SidebarService)];
    effect(() => {
      const detail = this.project();
      sidebar.setTitle(projectMenuScope(router, detail.id), detail.name);
    });
  }
}
