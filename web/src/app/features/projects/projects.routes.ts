import { Routes } from '@angular/router';
import { adminGuard } from '../../guards/auth.guard';
import { ProjectListPageComponent } from './components/project-list-page/project-list-page.component';
import { ProjectPageComponent } from './components/project-page/project-page.component';
import { ProjectSettingsPageComponent } from './components/project-settings-page/project-settings-page.component';

export const PROJECTS_ROUTES: Routes = [
  { path: '', component: ProjectListPageComponent, title: 'Projects · Lydius' },
  { path: ':projectId', component: ProjectPageComponent, title: 'Project · Lydius' },
  {
    path: ':projectId/settings',
    component: ProjectSettingsPageComponent,
    canActivate: [adminGuard],
    title: 'Project settings · Lydius',
  },
];
