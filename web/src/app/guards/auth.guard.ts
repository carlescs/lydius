import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

// Each guard injects before it awaits: `inject` only works synchronously.

/** Sends every page to the setup assistant until the first admin exists. */
export const setupCompleteGuard: CanActivateFn = async () => {
  const [auth, router] = [inject(AuthService), inject(Router)];
  const session = await auth.session();
  return session.setupRequired ? router.parseUrl('/setup') : true;
};

/** The setup assistant only opens while the server has no users. */
export const setupRequiredGuard: CanActivateFn = async () => {
  const [auth, router] = [inject(AuthService), inject(Router)];
  const session = await auth.session();
  return session.setupRequired ? true : router.parseUrl('/');
};

/** Pages for signed-in users; anyone else goes to sign in and comes back afterwards. */
export const signedInGuard: CanActivateFn = async (_route, state) => {
  const [auth, router] = [inject(AuthService), inject(Router)];
  const session = await auth.session();
  return session.user
    ? true
    : router.createUrlTree(['/sign-in'], { queryParams: { returnUrl: state.url } });
};

/** Pages for admins. Signed-out visitors go to sign in; other users get the overview. */
export const adminGuard: CanActivateFn = async (_route, state) => {
  const [auth, router] = [inject(AuthService), inject(Router)];
  const session = await auth.session();
  if (!session.user) {
    return router.createUrlTree(['/sign-in'], { queryParams: { returnUrl: state.url } });
  }
  return session.user.isAdmin ? true : router.parseUrl('/');
};
