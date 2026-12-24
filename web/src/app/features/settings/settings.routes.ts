import { IsActiveMatchOptions, Routes } from '@angular/router';
import { adminGuard } from '../../guards/auth.guard';
import { unsavedChangesGuard } from '../../guards/unsaved-changes.guard';
import { SIDEBAR_MENU, SidebarMenuFactory } from '../../services/sidebar.service';
import { QualityGateSettingsPageComponent } from './components/quality-gate-settings-page/quality-gate-settings-page.component';
import { ServerSettingsPageComponent } from './components/server-settings-page/server-settings-page.component';
import { SettingsLayoutComponent } from './components/settings-layout/settings-layout.component';
import { SignInSettingsPageComponent } from './components/sign-in-settings-page/sign-in-settings-page.component';

/** A section stays current on its own subpages (a project's settings) and whatever the query. */
const SECTION_ACTIVE: IsActiveMatchOptions = {
  paths: 'subset',
  queryParams: 'ignored',
  matrixParams: 'ignored',
  fragment: 'ignored',
};

/** The settings' sections, as a menu in the sidebar (ADR 0046). */
export const settingsMenu: SidebarMenuFactory = () => ({
  scope: '/settings',
  title: 'Settings',
  icon: 'settings',
  items: [
    {
      label: 'Projects',
      icon: 'folder',
      link: ['/settings/projects'],
      activeOptions: SECTION_ACTIVE,
    },
    { label: 'Users', icon: 'users', link: ['/settings/users'], activeOptions: SECTION_ACTIVE },
    { label: 'Sign-in', icon: 'key', link: ['/settings/sign-in'], activeOptions: SECTION_ACTIVE },
    { label: 'Rules', icon: 'shield', link: ['/settings/rules'], activeOptions: SECTION_ACTIVE },
    {
      label: 'Quality gate',
      icon: 'check-circle',
      link: ['/settings/quality-gate'],
      activeOptions: SECTION_ACTIVE,
    },
    {
      label: 'Server',
      icon: 'settings',
      link: ['/settings/server'],
      activeOptions: SECTION_ACTIVE,
    },
    {
      label: 'Tasks',
      icon: 'clock',
      link: ['/settings/tasks'],
      activeOptions: SECTION_ACTIVE,
    },
  ],
});

/** `/settings`: project, user, sign-in provider, rule, quality gate, server and task management, for admins only. */
export const SETTINGS_ROUTES: Routes = [
  {
    path: '',
    component: SettingsLayoutComponent,
    canActivate: [adminGuard],
    data: { [SIDEBAR_MENU]: settingsMenu },
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'projects' },
      {
        path: 'projects',
        loadChildren: () =>
          import('../projects/projects.routes').then((m) => m.PROJECT_SETTINGS_ROUTES),
      },
      {
        path: 'users',
        loadChildren: () => import('../users/users.routes').then((m) => m.USERS_ROUTES),
      },
      {
        path: 'sign-in',
        component: SignInSettingsPageComponent,
        title: 'Sign-in · Settings · Lydius',
      },
      {
        path: 'rules',
        loadChildren: () => import('../rules/rules.routes').then((m) => m.RULES_ROUTES),
      },
      {
        path: 'quality-gate',
        component: QualityGateSettingsPageComponent,
        canDeactivate: [unsavedChangesGuard],
        title: 'Quality gate · Settings · Lydius',
      },
      {
        path: 'server',
        component: ServerSettingsPageComponent,
        canDeactivate: [unsavedChangesGuard],
        title: 'Server · Settings · Lydius',
      },
      {
        path: 'tasks',
        loadChildren: () => import('../tasks/tasks.routes').then((m) => m.TASKS_ROUTES),
      },
    ],
  },
];
