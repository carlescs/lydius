import { Routes } from '@angular/router';
import { setupCompleteGuard, setupRequiredGuard, signedInGuard } from './guards/auth.guard';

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
        // Mounted at its own path: an empty-path lazy group would also match "/" and show a blank
        // page there instead of letting `signedInGuard` send the visitor to sign in.
        path: 'sign-in',
        loadChildren: () => import('./features/auth/auth.routes').then((m) => m.SIGN_IN_ROUTES),
      },
      {
        // The rest of the app is for signed-in users only (ADR 0015).
        path: '',
        canActivateChild: [signedInGuard],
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
            path: 'advisories',
            loadChildren: () =>
              import('./features/advisories/advisories.routes').then((m) => m.ADVISORIES_ROUTES),
          },
          {
            // Analyses live under their project; these are the old links (ADR 0059).
            path: 'analyses',
            loadChildren: () =>
              import('./features/analyses/legacy-analyses.routes').then(
                (m) => m.LEGACY_ANALYSES_ROUTES,
              ),
          },
          {
            path: 'settings',
            loadChildren: () =>
              import('./features/settings/settings.routes').then((m) => m.SETTINGS_ROUTES),
          },
          // User management and scheduled tasks moved under the settings.
          { path: 'users', redirectTo: '/settings/users' },
          { path: 'tasks', redirectTo: '/settings/tasks' },
          {
            path: '**',
            loadComponent: () =>
              import('./components/not-found/not-found.component').then((m) => m.NotFoundComponent),
            title: 'Not found · Lydius',
          },
        ],
      },
    ],
  },
];
