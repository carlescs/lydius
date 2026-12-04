import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable, InjectionToken } from '@angular/core';
import { Observable } from 'rxjs';

/** Base URL of the Lydius API. Same-origin by default: the dev server and nginx proxy `/api`. */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => '/api',
});

/** Thin client for the Lydius API. Feature services build on top of it. */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  /** Absolute API URL for a path such as `/projects`. Use with `httpResource` for signal-based reads. */
  url(path: string): string {
    return `${this.baseUrl.replace(/\/+$/, '')}/${path.replace(/^\/+/, '')}`;
  }

  get<T>(path: string): Observable<T> {
    return this.http.get<T>(this.url(path));
  }

  post<T>(path: string, body: unknown): Observable<T> {
    return this.http.post<T>(this.url(path), body);
  }

  put<T>(path: string, body: unknown): Observable<T> {
    return this.http.put<T>(this.url(path), body);
  }

  patch<T>(path: string, body: unknown): Observable<T> {
    return this.http.patch<T>(this.url(path), body);
  }

  delete<T>(path: string): Observable<T> {
    return this.http.delete<T>(this.url(path));
  }
}

/**
 * A message for an API error: the first validation error or the problem's `detail` when the API sent one
 * (ASP.NET Core problem details), otherwise `fallback`.
 */
export function apiErrorMessage(error: unknown, fallback: string): string {
  if (error instanceof HttpErrorResponse && error.error && typeof error.error === 'object') {
    const problem = error.error as { detail?: unknown; errors?: Record<string, unknown> };
    const firstError = Object.values(problem.errors ?? {})
      .flat()
      .find((value) => typeof value === 'string');
    if (typeof firstError === 'string') {
      return firstError;
    }
    if (typeof problem.detail === 'string' && problem.detail) {
      return problem.detail;
    }
  }
  if (error instanceof HttpErrorResponse && error.status === 429) {
    return 'Too many attempts. Wait a minute and try again.';
  }
  return fallback;
}
