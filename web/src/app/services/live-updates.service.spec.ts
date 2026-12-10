import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { loadSession } from '../testing/session';
import { LiveChange, LiveUpdatesService, liveRefreshDelayMs } from './live-updates.service';

const hub = vi.hoisted(() => ({
  handlers: {} as Record<string, (change: unknown) => void>,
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
        state: 'Disconnected',
        onreconnected: vi.fn(),
        onreconnecting: vi.fn(),
        onclose: vi.fn(),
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
});
