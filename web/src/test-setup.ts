/**
 * Every spec gets an inert SignalR client: signing in starts `LiveUpdatesService`, which loads `@microsoft/signalr`
 * on demand, and loading the real package could finish after a spec's environment was torn down. Specs that test the
 * connection mock it themselves (`live-updates.service.spec.ts`).
 */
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
        state: 'Disconnected',
        on: () => undefined,
        onreconnected: () => undefined,
        onreconnecting: () => undefined,
        onclose: () => undefined,
        // Never answers: specs see the indicator as before the first attempt settles, so it stays out of their way.
        start: () => new Promise<void>(() => undefined),
        stop: () => Promise.resolve(),
      };
    }
  },
}));
