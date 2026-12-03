import { Routes } from '@angular/router';
import { UsersPageComponent } from './components/users-page/users-page.component';

/** `/settings/users`; the settings already admit admins only. */
export const USERS_ROUTES: Routes = [
  { path: '', component: UsersPageComponent, title: 'Users · Settings · Lydius' },
];
