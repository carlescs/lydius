import { Routes } from '@angular/router';
import { DependenciesPageComponent } from './components/dependencies-page/dependencies-page.component';
import { IssuesPageComponent } from './components/issues-page/issues-page.component';
import { ManageProjectsPageComponent } from './components/manage-projects-page/manage-projects-page.component';
import { MergeRequestPageComponent } from './components/merge-request-page/merge-request-page.component';
import { MergeRequestsPageComponent } from './components/merge-requests-page/merge-requests-page.component';
import { ProjectListPageComponent } from './components/project-list-page/project-list-page.component';
import { ProjectPageComponent } from './components/project-page/project-page.component';
import { ProjectSettingsPageComponent } from './components/project-settings-page/project-settings-page.component';

export const PROJECTS_ROUTES: Routes = [
  { path: '', component: ProjectListPageComponent, title: 'Projects · Lydius' },
  { path: ':projectId', component: ProjectPageComponent, title: 'Project · Lydius' },
  { path: ':projectId/issues', component: IssuesPageComponent, title: 'Issues · Lydius' },
  {
    path: ':projectId/merge-requests',
    component: MergeRequestsPageComponent,
    title: 'Merge requests · Lydius',
  },
  {
    path: ':projectId/merge-requests/:mrId',
    component: MergeRequestPageComponent,
    title: 'Merge request · Lydius',
  },
  {
    path: ':projectId/dependencies',
    component: DependenciesPageComponent,
    title: 'Dependencies · Lydius',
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
    title: 'Project settings · Lydius',
  },
  {
    path: ':projectId/rules',
    component: ProjectSettingsPageComponent,
    data: { section: 'rules' },
    title: 'Project rules · Lydius',
  },
  {
    path: ':projectId/quality-gate',
    component: ProjectSettingsPageComponent,
    data: { section: 'quality-gate' },
    title: 'Project quality gate · Lydius',
  },
];
