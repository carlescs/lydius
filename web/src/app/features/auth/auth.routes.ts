import { Routes } from '@angular/router';
import { signedInGuard } from '../../guards/auth.guard';
import { AccountPageComponent } from './components/account-page/account-page.component';
import { SignInPageComponent } from './components/sign-in-page/sign-in-page.component';

export const AUTH_ROUTES: Routes = [
  { path: 'sign-in', component: SignInPageComponent, title: 'Sign in · Lydius' },
  {
    path: 'account',
    component: AccountPageComponent,
    canActivate: [signedInGuard],
    title: 'Account · Lydius',
  },
];
