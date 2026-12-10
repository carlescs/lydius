import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { loadSession } from '../testing/session';
import { LiveChange, LiveUpdatesService, liveRefreshDelayMs } from './live-updates.service';

const hub = vi.hoisted(() => ({
  handlers: {} as Record<string, (change?: unknown) => void>,
  state: 'Disconnected',
  start: vi.fn(() => Promise.resolve()),
  stop: vi.fn(() => Promise.resolve()),
}));

vi.mock('@microsoft/signalr', () => ({
  HttpTransportType: { WebSockets: 1, ServerSentEvents: 2, LongPolling: 4 },
  HubConnectionBuilder: class {
    withUrl() {
      return this;
    }
    withAutomaticReconnect() {
      return this;
    }
    build() {
      return {
        on: (name: string, handler: (change: unknown) => void) => (hub.handlers[name] = handler),
        get state() {
          return hub.state;
        },
        onreconnected: (handler: () => void) => (hub.handlers['reconnected'] = handler),
        onreconnecting: (handler: () => void) => (hub.handlers['reconnecting'] = handler),
        onclose: (handler: () => void) => (hub.handlers['close'] = handler),
        start: hub.start,
        stop: hub.stop,
      };
    }
  },
}));

const user = {
  id: '1',
  userName: 'ada',
  isAdmin: false,
  hasPassword: true,
  theme: 'system' as const,
  notifications: {},
};

describe('LiveUpdatesService', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    hub.start.mockClear();
    hub.stop.mockClear();
    hub.start.mockImplementation(() => Promise.resolve());
    hub.state = 'Disconnected';
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
  });
  afterEach(() => vi.useRealTimers());

  async function connected() {
    const http = TestBed.inject(HttpTestingController);
    const live = TestBed.inject(LiveUpdatesService);
    await loadSession(http, user as never);
    TestBed.tick();
    await vi.advanceTimersByTimeAsync(0);
    return live;
  }

  it('connects while signed in and not before', async () => {
    const http = TestBed.inject(HttpTestingController);
    TestBed.inject(LiveUpdatesService);
    await loadSession(http, null);
    TestBed.tick();
    await vi.advanceTimersByTimeAsync(0);
    expect(hub.start).not.toHaveBeenCalled();
  });

  it('collects a burst of changes into one refresh', async () => {
    const live = await connected();
    expect(hub.start).toHaveBeenCalledOnce();

    hub.handlers['changed']({ kind: 'analysis', projectId: 'p1' });
    hub.handlers['changed']({ kind: 'issues', projectId: null });
    expect(live.revision()).toBe(0);
    await vi.advanceTimersByTimeAsync(liveRefreshDelayMs);

    expect(live.revision()).toBe(1);
    expect(live.changes().map((c) => c.kind)).toEqual(['analysis', 'issues']);
  });

  it('reloads only resources the change concerns', async () => {
    const live = await connected();
    const mine = { reload: vi.fn(() => true) };
    const other = { reload: vi.fn(() => true) };
    const projectId = signal('p1');
    TestBed.runInInjectionContext(() => {
      live.keepFresh(mine, (c: LiveChange) => c.projectId === null || c.projectId === projectId());
      live.keepFresh(other, (c: LiveChange) => c.projectId === 'p2');
    });

    hub.handlers['changed']({ kind: 'analysis', projectId: 'p1' });
    await vi.advanceTimersByTimeAsync(liveRefreshDelayMs);
    TestBed.tick();

    expect(mine.reload).toHaveBeenCalledOnce();
    expect(other.reload).not.toHaveBeenCalled();
  });

  it('is settled and connected after the first connection', async () => {
    const live = await connected();

    expect(live.settled()).toBe(true);
    expect(live.connected()).toBe(true);
  });

  it('refreshes everything when the client reconnects by itself', async () => {
    const live = await connected();
    hub.handlers['reconnecting']();
    expect(live.connected()).toBe(false);

    hub.handlers['reconnected']();
    await vi.advanceTimersByTimeAsync(liveRefreshDelayMs);

    expect(live.connected()).toBe(true);
    expect(live.changes()).toEqual([{ kind: 'reconnected', projectId: null }]);
  });

  it('retries by hand after the client gave up, and refreshes once back', async () => {
    const live = await connected();
    hub.handlers['close']();
    expect(live.connected()).toBe(false);

    live.reconnect();
    await vi.advanceTimersByTimeAsync(liveRefreshDelayMs);

    expect(hub.start).toHaveBeenCalledTimes(2);
    expect(live.connected()).toBe(true);
    expect(live.revision()).toBe(1);
  });

  it('leaves a connection alone while the client is still retrying', async () => {
    const live = await connected();
    hub.handlers['reconnecting']();
    hub.state = 'Reconnecting';

    live.reconnect();

    expect(hub.start).toHaveBeenCalledOnce();
  });

  it('keeps trying every minute when the server cannot be reached', async () => {
    hub.start.mockImplementation(() => Promise.reject(new Error('offline')));
    const live = await connected();
    expect(live.connected()).toBe(false);
    expect(live.settled()).toBe(true);

    hub.start.mockImplementation(() => Promise.resolve());
    await vi.advanceTimersByTimeAsync(60_000);

    expect(live.connected()).toBe(true);
  });
});
