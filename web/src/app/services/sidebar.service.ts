import { BreakpointObserver } from '@angular/cdk/layout';
import {
  computed,
  DestroyRef,
  effect,
  EnvironmentInjector,
  inject,
  Injectable,
  runInInjectionContext,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  ActivatedRouteSnapshot,
  IsActiveMatchOptions,
  NavigationEnd,
  Params,
  Router,
} from '@angular/router';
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
  /** Also current while the URL is at or below this path (an analysis within the project's Analyses). */
  readonly alsoActiveUnder?: string;
}

/**
 * A page's own menu (a project's pages, for example), shown in the sidebar in place of the main
 * menu while the URL stays within `scope`.
 */
export interface SidebarMenu {
  /** URL path the menu belongs to, such as `/projects/p1`; leaving it drops the menu. */
  readonly scope: string;
  /** Names what the menu is about; a page can name it better with `setTitle()` (a project's name). */
  readonly title: string;
  /**
   * The page names the menu once its data is loaded (`setTitle()`): until then the sidebar shows a
   * placeholder rather than `title`, so the label does not flip from "Project" to the project's name.
   */
  readonly awaitsTitle?: boolean;
  readonly icon: IconName;
  readonly items: readonly SidebarMenuItem[];
  /** Set on a project's menu: its title then switches project (ADR 0084). */
  readonly project?: SidebarMenuProject;
}

/** The project a menu is about, and where the same page of another project is. */
export interface SidebarMenuProject {
  readonly id: string;
  readonly linkFor: (projectId: string) => readonly string[];
}

/** A menu as the sidebar shows it: `pending` while its page has yet to name it. */
export interface ShownSidebarMenu extends SidebarMenu {
  readonly pending: boolean;
}

/**
 * Builds the menu of a route from its snapshot (parameters, query), in an injection context. A
 * route declares it in its `data` as `sidebarMenu`, so the menu is there as soon as the URL is.
 */
export type SidebarMenuFactory = (route: ActivatedRouteSnapshot) => SidebarMenu;

/** The `data` key under which a route declares its `SidebarMenuFactory`. */
export const SIDEBAR_MENU = 'sidebarMenu';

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

  /** The menus the current route declares, outermost first (ADR 0046). */
  private readonly routeMenus = signal<readonly SidebarMenu[]>([]);
  /** The path of the current URL, without query, for items that stay current below another path. */
  readonly path = signal('');
  /** Better titles pages gave their menus, by scope. */
  private readonly titles = signal<Readonly<Record<string, string>>>({});

  /**
   * The current page's own menus, outermost first, each within the scope of the one before (the
   * settings, then a project's settings; ADR 0046).
   */
  readonly menus = computed((): readonly ShownSidebarMenu[] => {
    const titles = this.titles();
    return this.routeMenus().map((menu) => ({
      ...menu,
      title: titles[menu.scope] ?? menu.title,
      pending: !!menu.awaitsTitle && !(menu.scope in titles),
    }));
  });
  /** Which of `menus` the sidebar shows; -1 for the main menu, which the user can go back to. */
  readonly shownLevel = signal(-1);
  /** The innermost page menu, if any. */
  readonly menu = computed(() => this.menus().at(-1) ?? null);

  /** The menu of the project the user is in, if any. */
  readonly projectMenu = computed(() => {
    const menu = this.menu();
    return menu?.project ? { ...menu, project: menu.project } : null;
  });

  private readonly router = inject(Router);
  private readonly injector = inject(EnvironmentInjector);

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
    // The route declares its menus: read them after each navigation, and now if one already ended.
    const navigations = this.router.events
      .pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => this.readRouteMenus());
    inject(DestroyRef).onDestroy(() => navigations.unsubscribe());
    if (this.router.navigated) {
      this.readRouteMenus();
    }
  }

  /** Names the menu of `scope` better than its route could (a project's name, once loaded). */
  setTitle(scope: string, title: string): void {
    this.titles.update((titles) =>
      titles[scope] === title ? titles : { ...titles, [scope]: title },
    );
  }

  /** Whether the URL is at or below `item.alsoActiveUnder`. */
  isActiveUnder(item: SidebarMenuItem): boolean {
    const base = item.alsoActiveUnder;
    const path = this.path();
    return !!base && (path === base || path.startsWith(base + '/'));
  }

  /** Shows the page menu at `level` of `menus`, or the main menu with -1. */
  showLevel(level: number): void {
    this.shownLevel.set(Math.max(-1, Math.min(level, this.menus().length - 1)));
  }

  /** Back to the main menu; the page's menus stay one click away. */
  showMainMenu(): void {
    this.showLevel(-1);
  }

  /** Back to the innermost page menu. */
  showPageMenu(): void {
    this.showLevel(this.menus().length - 1);
  }

  /**
   * Builds the menus the routes of the current URL declare. A menu the user had not seen yet is
   * shown at once, the innermost one; moving within the menus' scopes keeps whichever the user chose.
   */
  private readRouteMenus(): void {
    this.path.set(this.router.url.split(/[?#]/)[0]);
    const next: SidebarMenu[] = [];
    for (
      let route: ActivatedRouteSnapshot | null = this.router.routerState.snapshot.root;
      route;
      route = route.firstChild
    ) {
      // The route's own data: a child inherits its parent's, which would declare the menu twice.
      const factory = route.routeConfig?.data?.[SIDEBAR_MENU] as SidebarMenuFactory | undefined;
      if (factory) {
        next.push(runInInjectionContext(this.injector, () => factory(route!)));
      }
    }
    const previous = this.routeMenus();
    const isNew = next.some((menu) => !previous.some((p) => p.scope === menu.scope));
    this.routeMenus.set(next);
    this.titles.update((titles) =>
      Object.fromEntries(
        Object.entries(titles).filter(([scope]) => next.some((m) => m.scope === scope)),
      ),
    );
    this.shownLevel.update((level) => (isNew ? next.length - 1 : Math.min(level, next.length - 1)));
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
