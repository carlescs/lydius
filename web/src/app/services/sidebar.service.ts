import { BreakpointObserver } from '@angular/cdk/layout';
import { computed, DestroyRef, effect, inject, Injectable, signal, untracked } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { IsActiveMatchOptions, NavigationEnd, Params, Router } from '@angular/router';
import { filter, map } from 'rxjs';
import type { IconName } from '../components/icon/icon.component';

/** Tailwind's `lg` breakpoint: from here on the sidebar is always shown, beside the page. */
export const DESKTOP_QUERY = '(min-width: 64rem)';
const COLLAPSED_KEY = 'lydius.sidebar.collapsed';

/** An entry of a page's own menu in the sidebar. */
export interface SidebarMenuItem {
  readonly label: string;
  readonly icon: IconName;
  readonly link: readonly string[];
  readonly queryParams?: Params | null;
  readonly activeOptions: IsActiveMatchOptions;
}

/**
 * A page's own menu (a project's pages, for example), shown in the sidebar in place of the main
 * menu while the URL stays within `scope`.
 */
export interface SidebarMenu {
  /** URL path the menu belongs to, such as `/projects/p1`; leaving it drops the menu. */
  readonly scope: string;
  /** Names what the menu is about, such as the project's name. */
  readonly title: string;
  readonly icon: IconName;
  readonly items: readonly SidebarMenuItem[];
}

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

  /** The current page's own menu, if it has one (ADR 0046). */
  readonly menu = signal<SidebarMenu | null>(null);
  /** Whether the sidebar shows `menu` (true) or the main menu, which the user can go back to. */
  readonly menuShown = signal(true);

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
    // A page's menu lasts while the URL stays within its scope, across that page's own navigations.
    const navigations = inject(Router)
      .events.pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe((event) => {
        const menu = this.menu();
        if (menu && !withinScope(event.urlAfterRedirects, menu.scope)) {
          this.menu.set(null);
          this.menuShown.set(true);
        }
      });
    inject(DestroyRef).onDestroy(() => navigations.unsubscribe());
  }

  /**
   * Shows a page's own menu instead of the main menu. Setting it again for the same scope (a new
   * branch, say) updates its entries and keeps whichever menu the user chose.
   */
  setMenu(menu: SidebarMenu): void {
    untracked(() => {
      if (this.menu()?.scope !== menu.scope) {
        this.menuShown.set(true);
      }
      this.menu.set(menu);
    });
  }

  /** Back to the main menu; the page's menu stays one click away. */
  showMainMenu(): void {
    this.menuShown.set(false);
  }

  /** Back to the page's own menu. */
  showPageMenu(): void {
    this.menuShown.set(true);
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

/** Whether `url`'s path is `scope` or below it. */
function withinScope(url: string, scope: string): boolean {
  const path = url.split(/[?#]/, 1)[0];
  return path === scope || path.startsWith(scope + '/');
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
