import { DestroyRef, inject, Injectable } from '@angular/core';

/**
 * Knows whether the page has edits that are not saved yet. Forms register with
 * `trackUnsavedChanges()`; `unsavedChangesGuard` and `AppComponent` (for closing the tab) ask here
 * before the page goes away.
 */
@Injectable({ providedIn: 'root' })
export class UnsavedChangesService {
  private readonly checks = new Set<() => boolean>();

  /** Asks `check` from now on; returns how to stop. */
  add(check: () => boolean): () => void {
    this.checks.add(check);
    return () => this.checks.delete(check);
  }

  hasChanges(): boolean {
    return [...this.checks].some((check) => check());
  }

  /** Stops asking the forms on the page, e.g. once what they edit has been deleted. */
  forget(): void {
    this.checks.clear();
  }
}

/** Warns before leaving while `dirty` says there are edits to lose. Call it from an injection context. */
export function trackUnsavedChanges(dirty: () => boolean): void {
  const remove = inject(UnsavedChangesService).add(dirty);
  inject(DestroyRef).onDestroy(remove);
}
