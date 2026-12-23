import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom, fromEvent, takeUntil } from 'rxjs';
import {
  CreateAdminRequest,
  CurrentUser,
  NotificationPreferences,
  OverviewPanelLayout,
  Session,
} from '../models/session.model';
import { Theme } from '../models/theme.model';
import { ApiService } from './api.service';
import { WebAuthnService } from './webauthn.service';

const signedOut: Session = { user: null, setupRequired: false };

/**
 * Who is signed in, and whether the server still needs its setup assistant. Loaded once from
 * `GET /api/auth/session` (route guards wait for it) and kept up to date by the actions below.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(ApiService);
  private readonly webAuthn = inject(WebAuthnService);
  private readonly state = signal<Session | undefined>(undefined);
  private readonly answered = signal(false);
  private loading?: Promise<Session>;

  /** Whether the first `session()` call has had its answer (or failed): until then, who is signed in is unknown. */
  readonly loaded = this.answered.asReadonly();
  readonly user = computed(() => this.state()?.user ?? null);
  readonly isAdmin = computed(() => this.user()?.isAdmin ?? false);
  readonly setupRequired = computed(() => this.state()?.setupRequired ?? false);

  /** The session, fetched on first use. When the API is unreachable, the app carries on as signed out. */
  session(): Promise<Session> {
    const current = this.state();
    if (current) {
      return Promise.resolve(current);
    }
    this.loading ??= firstValueFrom(this.api.get<Session>('/auth/session')).then(
      (session) => {
        this.state.set(session);
        this.answered.set(true);
        return session;
      },
      () => {
        this.loading = undefined; // try again on the next navigation
        this.answered.set(true);
        return signedOut;
      },
    );
    return this.loading;
  }

  async signIn(userName: string, password: string): Promise<CurrentUser> {
    const user = await firstValueFrom(
      this.api.post<CurrentUser>('/auth/sign-in', { userName, password }),
    );
    this.state.set({ user, setupRequired: false });
    return user;
  }

  /**
   * Signs in with a passkey the browser holds for this site; no user name needed. With `autofill`
   * it waits until the user picks a passkey in the user name field's suggestions. Resolves to null
   * when the user cancels (or `signal` aborts the request).
   */
  async signInWithPasskey(
    options: { autofill?: boolean; signal?: AbortSignal } = {},
  ): Promise<CurrentUser | null> {
    // Aborting also cancels a pending options request: its answer would replace the challenge
    // cookie of the request that took over.
    const options$ = this.api.post<PublicKeyCredentialRequestOptionsJSON>(
      '/auth/passkey/options',
      {},
    );
    const requestOptions = await firstValueFrom(
      options.signal ? options$.pipe(takeUntil(fromEvent(options.signal, 'abort'))) : options$,
      { defaultValue: null },
    );
    if (!requestOptions) {
      return null;
    }
    const credential = await this.webAuthn.get(requestOptions, options);
    if (!credential) {
      return null;
    }
    const user = await firstValueFrom(
      this.api.post<CurrentUser>('/auth/passkey/sign-in', credential),
    );
    this.state.set({ user, setupRequired: false });
    return user;
  }

  /** Forgets the user after the API rejected their session (expired, signed out elsewhere, user deleted). */
  sessionEnded(): void {
    if (this.state()?.user) {
      this.state.set(signedOut);
    }
  }

  async signOut(): Promise<void> {
    await firstValueFrom(this.api.post<void>('/auth/sign-out', {}));
    this.state.set(signedOut);
  }

  /** Runs the setup assistant's last step: creates the first admin, who is then signed in. */
  async createFirstAdmin(request: CreateAdminRequest): Promise<CurrentUser> {
    const user = await firstValueFrom(this.api.post<CurrentUser>('/setup/admin', request));
    this.state.set({ user, setupRequired: false });
    return user;
  }

  /** Saves the signed-in user's theme; the session's user follows. */
  setTheme(theme: Theme): Promise<CurrentUser> {
    return this.savePreferences({ theme });
  }

  /** Saves which events the signed-in user is notified of (ADR 0028); the session's user follows. */
  setNotifications(notifications: Partial<NotificationPreferences>): Promise<CurrentUser> {
    return this.savePreferences({ notifications });
  }

  /** Saves the projects the signed-in user hides from the overview's table (the whole list). */
  setHiddenOverviewProjects(hiddenProjects: readonly string[]): Promise<CurrentUser> {
    return this.savePreferences({ overview: { hiddenProjects } });
  }

  /** Saves where the signed-in user put the overview's panels; an empty list is the default layout (ADR 0080). */
  setOverviewLayout(layout: readonly OverviewPanelLayout[]): Promise<CurrentUser> {
    return this.savePreferences({ overview: { layout } });
  }

  private async savePreferences(body: object): Promise<CurrentUser> {
    const user = await firstValueFrom(this.api.put<CurrentUser>('/auth/preferences', body));
    this.state.update((session) => ({ setupRequired: false, ...session, user }));
    return user;
  }

  /** Without a current password for a user who has none yet (created by an OpenID Connect sign-in). */
  async changePassword(currentPassword: string | null, newPassword: string): Promise<void> {
    await firstValueFrom(this.api.post<void>('/auth/password', { currentPassword, newPassword }));
    const session = this.state();
    if (session?.user && !session.user.hasPassword) {
      this.state.set({ ...session, user: { ...session.user, hasPassword: true } });
    }
  }
}
