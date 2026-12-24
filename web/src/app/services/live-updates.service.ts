import { DestroyRef, effect, inject, Injectable, signal, untracked } from '@angular/core';
import type { HubConnection } from '@microsoft/signalr';
import { ApiService } from './api.service';
import { AuthService } from './auth.service';

/** What changed on the server, as pushed through `/api/live` (ADR 0056). */
export interface LiveChange {
  /** `analysis`, `issues`, `project` or `settings`. */
  readonly kind: string;
  /** The project it concerns, or null when it concerns every project. */
  readonly projectId: string | null;
}

/** How long to collect a burst of events (an upload and its follow-ups) into a single refresh. */
export const liveRefreshDelayMs = 300;
/** Wait before reconnecting by hand once the automatic attempts gave up. */
const retryDelayMs = 60_000;
const reconnectDelaysMs = [0, 2_000, 5_000, 10_000, 30_000];

/**
 * Live updates for the dashboard. While a user is signed in, keeps one SignalR connection to the server
 * (WebSockets, falling back to server-sent events or long polling behind proxies that block upgrades) and
 * bumps `revision` after a change. Pages do not read the pushed data: they refetch through the API, so
 * everything the server checks on a request still applies. Call `keepFresh` on a resource to have it reload.
 */
@Injectable({ providedIn: 'root' })
export class LiveUpdatesService {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly counter = signal(0);
  private readonly isConnected = signal(false);
  private connection?: HubConnection;
  private refreshTimer?: ReturnType<typeof setTimeout>;
  private retryTimer?: ReturnType<typeof setTimeout>;
  private pending: LiveChange[] = [];

  /** Goes up after every refresh moment: when changes arrived, and when the connection came back. */
  readonly revision = this.counter.asReadonly();
  /** The changes behind the latest revision. */
  readonly changes = signal<readonly LiveChange[]>([]);
  readonly connected = this.isConnected.asReadonly();
  /** Whether the first connection attempt has had its answer: until then, "not connected" is not news. */
  readonly settled = signal(false);

  constructor() {
    effect(() => {
      const signedIn = this.auth.user() !== null;
      untracked(() => (signedIn ? void this.start() : void this.stop()));
    });
    this.destroyRef.onDestroy(() => void this.stop());
    // A tab coming back to the front retries at once instead of waiting for the next automatic attempt.
    if (typeof document !== 'undefined') {
      const onVisible = () => document.visibilityState === 'visible' && this.reconnect();
      document.addEventListener('visibilitychange', onVisible);
      this.destroyRef.onDestroy(() => document.removeEventListener('visibilitychange', onVisible));
    }
  }

  /**
   * Reloads `resource` after changes, keeping what it shows meanwhile. Call from an injection context.
   * `relevant` can leave out changes that do not concern the resource.
   */
  keepFresh<R extends { reload(): boolean }>(
    resource: R,
    relevant: (change: LiveChange) => boolean = () => true,
  ): R {
    let seen = this.counter();
    effect(() => {
      const revision = this.counter();
      if (revision === seen) return;
      seen = revision;
      if (untracked(() => this.changes()).some(relevant)) {
        untracked(() => resource.reload());
      }
    });
    return resource;
  }

  /** Reloads what is on the page after a change made here, which the server's own event may not reach. */
  refresh(): void {
    this.received({ kind: 'issues', projectId: null });
  }

  /** Tries again now, for the indicator's "click to reconnect". */
  reconnect(): void {
    const connection = this.connection;
    if (connection && !this.isConnected() && this.auth.user() !== null)
      void this.connect(connection);
  }

  private async start(): Promise<void> {
    if (this.connection) return;
    // Loaded on demand: signed-out pages (sign-in, setup) do not need the client.
    const { HttpTransportType, HubConnectionBuilder } = await import('@microsoft/signalr');
    if (this.connection || this.auth.user() === null) return;
    let connection: HubConnection;
    try {
      connection = new HubConnectionBuilder()
        .withUrl(this.api.url('/live'), {
          // Not skipping negotiation: it lets the client fall back when a proxy blocks WebSockets.
          transport:
            HttpTransportType.WebSockets |
            HttpTransportType.ServerSentEvents |
            HttpTransportType.LongPolling,
        })
        .withAutomaticReconnect(reconnectDelaysMs)
        .build();
    } catch {
      return; // no usable address (not a browser): pages still work without live updates
    }
    this.connection = connection;
    connection.on('changed', (change: LiveChange) => this.received(change));
    connection.onreconnected(() => {
      this.isConnected.set(true);
      this.settled.set(true);
      // Changes may have been missed while disconnected: refresh everything.
      this.received({ kind: 'reconnected', projectId: null });
    });
    connection.onreconnecting(() => this.isConnected.set(false));
    connection.onclose(() => {
      this.isConnected.set(false);
      this.settled.set(true);
      if (this.connection === connection) this.scheduleRetry();
    });
    await this.connect(connection);
  }

  private async connect(connection: HubConnection): Promise<void> {
    // start() only works on a closed connection; while the client retries by itself, leave it be.
    if (String(connection.state) !== 'Disconnected') return;
    const retried = this.settled();
    try {
      await connection.start();
      this.isConnected.set(true);
      this.settled.set(true);
      // Reconnecting by hand: changes may have been missed meanwhile.
      if (retried) this.received({ kind: 'reconnected', projectId: null });
    } catch {
      this.settled.set(true);
      // Signed out, offline or no support on this server: the pages still work, they just do not update by themselves.
      this.isConnected.set(false);
      if (this.connection === connection) this.scheduleRetry();
    }
  }

  private scheduleRetry(): void {
    clearTimeout(this.retryTimer);
    this.retryTimer = setTimeout(() => {
      const connection = this.connection;
      if (connection && this.auth.user() !== null) void this.connect(connection);
    }, retryDelayMs);
  }

  private received(change: LiveChange): void {
    this.pending.push(change);
    clearTimeout(this.refreshTimer);
    this.refreshTimer = setTimeout(() => {
      this.changes.set(this.pending);
      this.pending = [];
      this.counter.update((n) => n + 1);
    }, liveRefreshDelayMs);
  }

  private async stop(): Promise<void> {
    clearTimeout(this.refreshTimer);
    clearTimeout(this.retryTimer);
    this.pending = [];
    const connection = this.connection;
    this.connection = undefined;
    this.isConnected.set(false);
    this.settled.set(false);
    await connection?.stop();
  }
}
