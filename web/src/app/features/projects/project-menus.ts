import { effect, inject } from '@angular/core';
import { ActivatedRouteSnapshot, IsActiveMatchOptions, Router } from '@angular/router';
import { SidebarMenu, SidebarMenuFactory, SidebarService } from '../../services/sidebar.service';

const EXACT_ACTIVE: IsActiveMatchOptions = {
  paths: 'exact',
  queryParams: 'ignored',
  matrixParams: 'ignored',
  fragment: 'ignored',
};

const SUBSET_ACTIVE: IsActiveMatchOptions = { ...EXACT_ACTIVE, paths: 'subset' };

/** The scope of a project's menu; `ProjectHeaderComponent` names it with the project's name. */
export function projectMenuScope(router: Router, projectId: string): string {
  return router.createUrlTree(['/projects', projectId]).toString();
}

/**
 * Names the project's menu in the sidebar once a page has loaded the project (an analysis page
 * knows it from its own data); until then the menu shows a placeholder.
 */
export function nameProjectMenu(project: () => { id: string; name: string } | undefined): void {
  const [router, sidebar] = [inject(Router), inject(SidebarService)];
  effect(() => {
    const p = project();
    if (p) sidebar.setTitle(projectMenuScope(router, p.id), p.name);
  });
}

/** The scope of a project's settings menu, named by `ProjectSettingsPageComponent`. */
export function projectSettingsMenuScope(router: Router, projectId: string): string {
  return router.createUrlTree(['/settings/projects', projectId]).toString();
}

/**
 * A project's pages (ADR 0046). Branch-scoped pages keep the branch in the URL; merge requests are
 * not scoped to a branch.
 */
export const projectMenu: SidebarMenuFactory = (route: ActivatedRouteSnapshot): SidebarMenu => {
  const id = route.paramMap.get('projectId')!;
  const branch = route.queryParamMap.get('branch');
  const branchParams = { branch };
  return {
    scope: projectMenuScope(inject(Router), id),
    title: 'Project',
    awaitsTitle: true,
    icon: 'folder',
    items: [
      {
        label: 'Analyses',
        icon: 'clock',
        link: ['/projects', id],
        queryParams: branchParams,
        activeOptions: EXACT_ACTIVE,
        alsoActiveUnder: `/projects/${encodeURIComponent(id)}/analyses`,
      },
      {
        label: 'Issues',
        icon: 'warning',
        link: ['/projects', id, 'issues'],
        queryParams: branchParams,
        activeOptions: EXACT_ACTIVE,
      },
      {
        label: 'Merge requests',
        icon: 'git-pull-request',
        link: ['/projects', id, 'merge-requests'],
        queryParams: null,
        activeOptions: SUBSET_ACTIVE,
      },
      {
        label: 'Dependencies',
        icon: 'package',
        link: ['/projects', id, 'dependencies'],
        queryParams: branchParams,
        activeOptions: EXACT_ACTIVE,
      },
      {
        label: 'Architecture',
        icon: 'git-branch',
        link: ['/projects', id, 'architecture'],
        queryParams: branchParams,
        activeOptions: EXACT_ACTIVE,
      },
    ],
  };
};

/** A project's settings sections, within the settings' menu (ADR 0046). */
export const projectSettingsMenu: SidebarMenuFactory = (
  route: ActivatedRouteSnapshot,
): SidebarMenu => {
  const id = route.paramMap.get('projectId')!;
  const base = ['/settings/projects', id];
  return {
    scope: projectSettingsMenuScope(inject(Router), id),
    title: 'Project',
    awaitsTitle: true,
    icon: 'folder',
    items: [
      { label: 'General', icon: 'settings', link: base, activeOptions: EXACT_ACTIVE },
      { label: 'Rules', icon: 'shield', link: [...base, 'rules'], activeOptions: EXACT_ACTIVE },
      {
        label: 'Quality gate',
        icon: 'check-circle',
        link: [...base, 'quality-gate'],
        activeOptions: EXACT_ACTIVE,
      },
      {
        label: 'Exclusions',
        icon: 'eye-off',
        link: [...base, 'exclusions'],
        activeOptions: EXACT_ACTIVE,
      },
    ],
  };
};
