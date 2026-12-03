import { BreakpointObserver } from '@angular/cdk/layout';
import { computed, effect, inject, Injectable, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';

/** Tailwind's `lg` breakpoint: from here on the sidebar is always shown, beside the page. */
export const DESKTOP_QUERY = '(min-width: 64rem)';
const COLLAPSED_KEY = 'lydius.sidebar.collapsed';

/**
 * The sidebar's state. On desktop it sits beside the page and can be collapsed to icons (the
 * choice is remembered); on smaller screens it is a drawer, opened from the top bar.
 */
@Injectable({ providedIn: 'root' })
export class SidebarService {
  readonly isDesktop = toSignal(
    inject(BreakpointObserver)
      .observe(DESKTOP_QUERY)
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );

  /** Desktop: whether only icons are shown. */
  readonly collapsed = signal(readCollapsed());
  /** Mobile: whether the drawer is open. */
  readonly open = signal(false);

  /** Whether the sidebar shows icons only right now (never on mobile, where it is a drawer). */
  readonly compact = computed(() => this.isDesktop() && this.collapsed());
  /** Whether the drawer covers the page right now. */
  readonly drawerOpen = computed(() => !this.isDesktop() && this.open());

  constructor() {
    effect(() => writeCollapsed(this.collapsed()));
    // Growing to desktop width leaves no drawer to close later.
    effect(() => {
      if (this.isDesktop()) {
        this.open.set(false);
      }
    });
  }

  toggleCollapsed(): void {
    this.collapsed.update((value) => !value);
  }

  toggleOpen(): void {
    this.open.update((value) => !value);
  }

  close(): void {
    this.open.set(false);
  }
}

function readCollapsed(): boolean {
  try {
    return localStorage.getItem(COLLAPSED_KEY) === 'true';
  } catch {
    return false; // storage blocked
  }
}

function writeCollapsed(value: boolean): void {
  try {
    localStorage.setItem(COLLAPSED_KEY, String(value));
  } catch {
    // storage blocked: the choice lasts until the page is reloaded
  }
}
