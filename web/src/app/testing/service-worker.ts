import { Provider } from '@angular/core';
import { SwPush, SwUpdate, UnrecoverableStateEvent, VersionEvent } from '@angular/service-worker';
import { BehaviorSubject, Subject } from 'rxjs';

/** Stands in for the service worker's `SwUpdate`, so specs can announce new versions. */
export class FakeSwUpdate {
  readonly versionUpdates = new Subject<VersionEvent>();
  readonly unrecoverable = new Subject<UnrecoverableStateEvent>();

  constructor(readonly isEnabled = true) {}

  announceNewVersion(): void {
    this.versionUpdates.next({
      type: 'VERSION_READY',
      currentVersion: { hash: 'old' },
      latestVersion: { hash: 'new' },
    });
  }
}

export function provideFakeSwUpdate(fake = new FakeSwUpdate()): Provider {
  return { provide: SwUpdate, useValue: fake };
}

/** Stands in for the service worker's `SwPush`: subscribes with a made-up endpoint, or fails like a refused prompt. */
export class FakeSwPush {
  readonly subscription = new BehaviorSubject<PushSubscription | null>(null);
  /** What `requestSubscription` rejects with; null to succeed. */
  refuseWith: Error | null = null;
  requestedKey: string | null = null;

  constructor(readonly isEnabled = true) {}

  /** Makes this browser hold a subscription to `endpoint`, as if it subscribed earlier. */
  subscribed(endpoint: string): void {
    this.subscription.next(fakePushSubscription(endpoint));
  }

  async requestSubscription(options: { serverPublicKey: string }): Promise<PushSubscription> {
    this.requestedKey = options.serverPublicKey;
    if (this.refuseWith) {
      throw this.refuseWith;
    }
    const subscription = fakePushSubscription('https://fcm.googleapis.com/fcm/send/new');
    this.subscription.next(subscription);
    return subscription;
  }

  async unsubscribe(): Promise<void> {
    this.subscription.next(null);
  }
}

function fakePushSubscription(endpoint: string): PushSubscription {
  return {
    endpoint,
    toJSON: () => ({ endpoint, expirationTime: null, keys: { p256dh: 'BPk', auth: 'au' } }),
  } as unknown as PushSubscription;
}

export function provideFakeSwPush(fake = new FakeSwPush()): Provider[] {
  return [
    { provide: FakeSwPush, useValue: fake },
    { provide: SwPush, useValue: fake },
  ];
}
