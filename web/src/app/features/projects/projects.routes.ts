import { Routes } from '@angular/router';
import { unsavedChangesGuard } from '../../guards/unsaved-changes.guard';
import { SIDEBAR_MENU } from '../../services/sidebar.service';
import { ArchitecturePageComponent } from './components/architecture-page/architecture-page.component';
import { DependenciesPageComponent } from './components/dependencies-page/dependencies-page.component';
import { IssuesPageComponent } from './components/issues-page/issues-page.component';
import { ManageProjectsPageComponent } from './components/manage-projects-page/manage-projects-page.component';
import { MergeRequestPageComponent } from './components/merge-request-page/merge-request-page.component';
import { MergeRequestsPageComponent } from './components/merge-requests-page/merge-requests-page.component';
import { ProjectAnalysesPageComponent } from './components/project-analyses-page/project-analyses-page.component';
import { ProjectListPageComponent } from './components/project-list-page/project-list-page.component';
import { ProjectPageComponent } from './components/project-page/project-page.component';
import { projectMenu, projectSettingsMenu } from './project-menus';
import { ProjectSettingsPageComponent } from './components/project-settings-page/project-settings-page.component';

export const PROJECTS_ROUTES: Routes = [
  { path: '', component: ProjectListPageComponent, title: 'Projects · Lydius' },
  {
    path: ':projectId',
    component: ProjectPageComponent,
    data: { [SIDEBAR_MENU]: projectMenu },
    title: 'Project · Lydius',
  },
  {
    path: ':projectId/issues',
    component: IssuesPageComponent,
    data: { [SIDEBAR_MENU]: projectMenu },
    title: 'Issues · Lydius',
  },
  {
    path: ':projectId/merge-requests',
    component: MergeRequestsPageComponent,
    data: { [SIDEBAR_MENU]: projectMenu },
    title: 'Merge requests · Lydius',
  },
  {
    path: ':projectId/merge-requests/:mrId',
    component: MergeRequestPageComponent,
    data: { [SIDEBAR_MENU]: projectMenu },
    title: 'Merge request · Lydius',
  },
  {
    path: ':projectId/dependencies',
    component: DependenciesPageComponent,
    data: { [SIDEBAR_MENU]: projectMenu },
    title: 'Dependencies · Lydius',
  },
  {
    path: ':projectId/architecture',
    component: ArchitecturePageComponent,
    data: { [SIDEBAR_MENU]: projectMenu },
    title: 'Architecture · Lydius',
  },
  {
    path: ':projectId/analyses',
    pathMatch: 'full',
    component: ProjectAnalysesPageComponent,
    data: { [SIDEBAR_MENU]: projectMenu },
    title: 'Analyses · Lydius',
  },
  {
    // An analysis and its findings stay inside the project, with its menu (ADR 0059).
    path: ':projectId/analyses',
    data: { [SIDEBAR_MENU]: projectMenu },
    loadChildren: () => import('../analyses/analyses.routes').then((m) => m.ANALYSES_ROUTES),
  },
  // A project's settings moved under the settings.
  { path: ':projectId/settings', redirectTo: '/settings/projects/:projectId' },
];

/** `/settings/projects`; the settings already admit admins only. */
export const PROJECT_SETTINGS_ROUTES: Routes = [
  { path: '', component: ManageProjectsPageComponent, title: 'Projects · Settings · Lydius' },
  {
    path: ':projectId',
    component: ProjectSettingsPageComponent,
    canDeactivate: [unsavedChangesGuard],
    data: { [SIDEBAR_MENU]: projectSettingsMenu },
    title: 'Project settings · Lydius',
  },
  {
    path: ':projectId/rules',
    component: ProjectSettingsPageComponent,
    canDeactivate: [unsavedChangesGuard],
    data: { [SIDEBAR_MENU]: projectSettingsMenu, section: 'rules' },
    title: 'Project rules · Lydius',
  },
  {
    path: ':projectId/quality-gate',
    component: ProjectSettingsPageComponent,
    canDeactivate: [unsavedChangesGuard],
    data: { [SIDEBAR_MENU]: projectSettingsMenu, section: 'quality-gate' },
    title: 'Project quality gate · Lydius',
  },
  {
    path: ':projectId/exclusions',
    component: ProjectSettingsPageComponent,
    canDeactivate: [unsavedChangesGuard],
    data: { [SIDEBAR_MENU]: projectSettingsMenu, section: 'exclusions' },
    title: 'Project exclusions · Lydius',
  },
];
