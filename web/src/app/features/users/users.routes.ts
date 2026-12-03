import { Routes } from '@angular/router';
import { adminGuard } from '../../guards/auth.guard';
import { UsersPageComponent } from './components/users-page/users-page.component';

export const USERS_ROUTES: Routes = [
  { path: '', component: UsersPageComponent, canActivate: [adminGuard], title: 'Users · Lydius' },
];
