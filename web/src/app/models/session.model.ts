import { Theme } from './theme.model';

/** The signed-in user (`CurrentUser` in the API). */
export interface CurrentUser {
  readonly id: string;
  readonly userName: string;
  readonly displayName: string | null;
  readonly isAdmin: boolean;
  /** Their colour theme, applied on every device they sign in on (ADR 0027). */
  readonly theme: Theme;
}

/** Response of `GET /api/auth/session`: who is signed in, and whether the setup assistant must run first. */
export interface Session {
  readonly user: CurrentUser | null;
  readonly setupRequired: boolean;
}

/** Body of `POST /api/setup/admin`. */
export interface CreateAdminRequest {
  /** From the API's log at startup, or the server's `Lydius:SetupToken` setting. */
  readonly setupToken: string;
  readonly userName: string;
  readonly displayName: string | null;
  readonly password: string;
}

/** Rules the API enforces for user names and passwords, repeated for early feedback in forms. */
export const USER_NAME_PATTERN = /^[\p{L}\p{N}._@-]+$/u;
export const MIN_PASSWORD_LENGTH = 8;
