import { inject } from '@angular/core';
import { CanActivateFn, Router, UrlTree } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { ToastService } from '../services/toast.service';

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
  return session.user ? true : signInUrl(router, state.url);
};

/** The sign-in page; visitors who are already signed in go to the overview. */
export const signedOutGuard: CanActivateFn = async () => {
  const [auth, router] = [inject(AuthService), inject(Router)];
  const session = await auth.session();
  return session.user ? router.parseUrl('/') : true;
};

/** Pages for admins. Signed-out visitors go to sign in; other users get the overview, and are told why. */
export const adminGuard: CanActivateFn = async (_route, state) => {
  const [auth, router, toasts] = [inject(AuthService), inject(Router), inject(ToastService)];
  const session = await auth.session();
  if (!session.user) {
    return signInUrl(router, state.url);
  }
  if (session.user.isAdmin) {
    return true;
  }
  toasts.show('Only admins can open the settings.', 'error');
  return router.parseUrl('/');
};

/** The sign-in page, coming back to `returnUrl` afterwards (left out for the overview). */
export function signInUrl(router: Router, returnUrl: string): UrlTree {
  return router.createUrlTree(
    ['/sign-in'],
    returnUrl && returnUrl !== '/' ? { queryParams: { returnUrl } } : {},
  );
}
