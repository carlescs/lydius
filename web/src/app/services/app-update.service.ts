import { DestroyRef, inject, Injectable, signal } from '@angular/core';
import { SwUpdate } from '@angular/service-worker';

/**
 * Watches the service worker that makes the dashboard installable (ADR 0022). A new version is
 * downloaded in the background and only taken into use on reload, so nothing changes under the
 * user's feet: `ready` turns on and the app offers the reload. If the cached version can no longer
 * be served (its files are gone from the server), the page reloads straight away.
 */
@Injectable({ providedIn: 'root' })
export class AppUpdateService {
  private readonly updates = inject(SwUpdate);

  /** Whether a new version has been downloaded and is used after a reload. */
  readonly ready = signal(false);

  constructor() {
    if (!this.updates.isEnabled) {
      return;
    }
    const subscription = this.updates.versionUpdates.subscribe((event) => {
      if (event.type === 'VERSION_READY') {
        this.ready.set(true);
      }
    });
    subscription.add(this.updates.unrecoverable.subscribe(() => this.reload()));
    inject(DestroyRef).onDestroy(() => subscription.unsubscribe());
  }

  reload(): void {
    document.location.reload();
  }
}
