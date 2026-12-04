import { Provider } from '@angular/core';
import { SwUpdate, UnrecoverableStateEvent, VersionEvent } from '@angular/service-worker';
import { Subject } from 'rxjs';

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
