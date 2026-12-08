import { Routes } from '@angular/router';
import { adminGuard } from '../../guards/auth.guard';
import { QualityGateSettingsPageComponent } from './components/quality-gate-settings-page/quality-gate-settings-page.component';
import { ServerSettingsPageComponent } from './components/server-settings-page/server-settings-page.component';
import { SettingsLayoutComponent } from './components/settings-layout/settings-layout.component';

/** `/settings`: project, user, rule and quality gate management and server settings, for admins only. */
export const SETTINGS_ROUTES: Routes = [
  {
    path: '',
    component: SettingsLayoutComponent,
    canActivate: [adminGuard],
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
        path: 'rules',
        loadChildren: () => import('../rules/rules.routes').then((m) => m.RULES_ROUTES),
      },
      {
        path: 'quality-gate',
        component: QualityGateSettingsPageComponent,
        title: 'Quality gate · Settings · Lydius',
      },
      {
        path: 'server',
        component: ServerSettingsPageComponent,
        title: 'Server · Settings · Lydius',
      },
    ],
  },
];
