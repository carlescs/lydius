import { Routes } from '@angular/router';
import { setupCompleteGuard, setupRequiredGuard } from './guards/auth.guard';

export const routes: Routes = [
  {
    path: 'setup',
    canActivate: [setupRequiredGuard],
    loadChildren: () => import('./features/setup/setup.routes').then((m) => m.SETUP_ROUTES),
  },
  {
    // Everything else waits until the setup assistant has created the first admin.
    path: '',
    canActivateChild: [setupCompleteGuard],
    children: [
      {
        path: '',
        loadChildren: () => import('./features/home/home.routes').then((m) => m.HOME_ROUTES),
      },
      {
        path: '',
        loadChildren: () => import('./features/auth/auth.routes').then((m) => m.AUTH_ROUTES),
      },
      {
        path: 'projects',
        loadChildren: () =>
          import('./features/projects/projects.routes').then((m) => m.PROJECTS_ROUTES),
      },
      {
        path: 'analyses',
        loadChildren: () =>
          import('./features/analyses/analyses.routes').then((m) => m.ANALYSES_ROUTES),
      },
      {
        path: 'users',
        loadChildren: () => import('./features/users/users.routes').then((m) => m.USERS_ROUTES),
      },
      {
        path: '**',
        loadComponent: () =>
          import('./components/not-found/not-found.component').then((m) => m.NotFoundComponent),
        title: 'Not found · Lydius',
      },
    ],
  },
];
