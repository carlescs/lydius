import { Routes } from '@angular/router';
import { TasksPageComponent } from './components/tasks-page/tasks-page.component';

/** `/settings/tasks`; the settings already admit admins only. */
export const TASKS_ROUTES: Routes = [
  { path: '', component: TasksPageComponent, title: 'Tasks · Settings · Lydius' },
];
