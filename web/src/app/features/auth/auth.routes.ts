import { Routes } from '@angular/router';
import { signedOutGuard } from '../../guards/auth.guard';
import { AccountPageComponent } from './components/account-page/account-page.component';
import { SignInPageComponent } from './components/sign-in-page/sign-in-page.component';

/** The only page open to signed-out visitors (once setup is done). */
export const SIGN_IN_ROUTES: Routes = [
  {
    path: 'sign-in',
    component: SignInPageComponent,
    canActivate: [signedOutGuard],
    title: 'Sign in · Lydius',
  },
];

/** Pages about the signed-in user; the app's routes already require signing in. */
export const AUTH_ROUTES: Routes = [
  { path: 'account', component: AccountPageComponent, title: 'Account · Lydius' },
];
