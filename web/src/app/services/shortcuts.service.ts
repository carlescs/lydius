import { commandKey } from './keyboard';
import { DestroyRef, inject, Injectable, signal } from '@angular/core';

/** A keyboard shortcut, as the shortcuts dialog lists it. */
export interface Shortcut {
  readonly keys: readonly string[];
  readonly action: string;
}

/** Shortcuts that work on every page. */
const GLOBAL_SHORTCUTS: readonly Shortcut[] = [
  { keys: [commandKey(), 'K'], action: 'Search, or jump to a project or page' },
  { keys: ['?'], action: 'Show these shortcuts' },
  { keys: ['Esc'], action: 'Close a dialog or the full-screen view' },
];

/**
 * The shortcuts that work right now, for the `?` dialog: pages and directives add theirs while they
 * are shown (`useShortcuts`), so the dialog never lists a key that does nothing on the page.
 */
@Injectable({ providedIn: 'root' })
export class ShortcutsService {
  private readonly registered = signal<readonly (readonly Shortcut[])[]>([]);

  /** The page's shortcuts, deduplicated by action, then the global ones. */
  available(): readonly Shortcut[] {
    const seen = new Set<string>();
    const page = this.registered()
      .flat()
      .filter((s) => !seen.has(s.action) && !!seen.add(s.action));
    return [...page, ...GLOBAL_SHORTCUTS];
  }

  /** Adds `shortcuts` until `remove` is called. */
  add(shortcuts: readonly Shortcut[]): () => void {
    this.registered.update((all) => [...all, shortcuts]);
    return () => this.registered.update((all) => all.filter((s) => s !== shortcuts));
  }
}

/**
 * Lists `shortcuts` in the `?` dialog while the calling component or directive exists. Returns the
 * function that removes them sooner.
 */
export function useShortcuts(shortcuts: readonly Shortcut[]): () => void {
  const remove = inject(ShortcutsService).add(shortcuts);
  inject(DestroyRef).onDestroy(remove);
  return remove;
}
