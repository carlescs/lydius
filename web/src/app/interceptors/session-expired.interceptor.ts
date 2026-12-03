import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { signInUrl } from '../guards/auth.guard';
import { API_BASE_URL } from '../services/api.service';
import { AuthService } from '../services/auth.service';

/**
 * When the API answers 401 to a signed-in user (the session expired, their password was changed elsewhere or
 * they were deleted), forgets the user and sends them to sign in, coming back to the page they were on.
 * The sign-in and session endpoints answer for themselves.
 */
export const sessionExpiredInterceptor: HttpInterceptorFn = (request, next) => {
  const [auth, router, baseUrl] = [inject(AuthService), inject(Router), inject(API_BASE_URL)];
  return next(request).pipe(
    catchError((error: unknown) => {
      const authPath = `${baseUrl.replace(/\/+$/, '')}/auth/`;
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        !request.url.startsWith(authPath) &&
        auth.user()
      ) {
        auth.sessionEnded();
        void router.navigateByUrl(signInUrl(router, router.url));
      }
      return throwError(() => error);
    }),
  );
};
