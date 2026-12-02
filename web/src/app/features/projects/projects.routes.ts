import { Routes } from '@angular/router';
import { ProjectListPageComponent } from './components/project-list-page/project-list-page.component';
import { ProjectPageComponent } from './components/project-page/project-page.component';

export const PROJECTS_ROUTES: Routes = [
  { path: '', component: ProjectListPageComponent, title: 'Projects · Lydius' },
  { path: ':projectId', component: ProjectPageComponent, title: 'Project · Lydius' },
];
