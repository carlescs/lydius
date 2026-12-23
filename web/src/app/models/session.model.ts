import { Theme } from './theme.model';

/** The signed-in user (`CurrentUser` in the API). */
export interface CurrentUser {
  readonly id: string;
  readonly userName: string;
  readonly displayName: string | null;
  readonly isAdmin: boolean;
  /** Their colour theme, applied on every device they sign in on (ADR 0027). */
  readonly theme: Theme;
  /** Which events their devices are notified of (ADR 0028). */
  readonly notifications: NotificationPreferences;
  /** How they set up the overview page, on every device they sign in on. */
  readonly overview: OverviewPreferences;
  /** False for users created at their first OpenID Connect sign-in, until they set a password (ADR 0053). */
  readonly hasPassword: boolean;
}

/** The user's overview page (`OverviewPreferences` in the API). */
export interface OverviewPreferences {
  /** Ids of the projects hidden from the projects table; new projects show. */
  readonly hiddenProjects: readonly string[];
  /** Where the panels are (ADR 0080); empty for the default layout. */
  readonly layout: readonly OverviewPanelLayout[];
}

/** One panel of the user's overview (`OverviewPanel` in the API), on a grid of six units across. */
export interface OverviewPanelLayout {
  readonly id: string;
  /** Column, in units from 0. */
  readonly x: number;
  /** Row, from 0. */
  readonly y: number;
  /** Width in units. */
  readonly w: number;
  /** Height in rows. */
  readonly h: number;
  readonly hidden: boolean;
}

/** Push notifications the user wants (`NotificationPreferences` in the API). */
export interface NotificationPreferences {
  /** The quality gate fails on a project's main branch. On by default. */
  readonly mainGateFailed: boolean;
  /** The quality gate fails on a merge request. Off by default. */
  readonly mergeRequestGateFailed: boolean;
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
