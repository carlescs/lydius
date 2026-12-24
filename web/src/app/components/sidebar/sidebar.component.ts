import { CdkTrapFocus } from '@angular/cdk/a11y';
import { NgTemplateOutlet } from '@angular/common';
import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  Injector,
  signal,
} from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter, take } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { JumpService } from '../../services/jump.service';
import { ServerInfoService } from '../../services/server-info.service';
import { SidebarService } from '../../services/sidebar.service';
import { BrandComponent } from '../brand/brand.component';
import { IconComponent, IconName } from '../icon/icon.component';
import { LiveIndicatorComponent } from '../live-indicator/live-indicator.component';

interface NavItem {
  readonly label: string;
  readonly path: string;
  readonly icon: IconName;
  readonly exact: boolean;
}

/**
 * The app's navigation. From the `lg` breakpoint a sidebar beside the page, collapsible to icons;
 * below it a drawer over the page opened from the top bar. Shown to signed-in users only (see
 * AppComponent). A page with its own menu (a project's pages) slides it in over the main menu (and
 * a nested one over that), with a way back and forth between them.
 */
@Component({
  selector: 'app-sidebar',
  imports: [
    NgTemplateOutlet,
    RouterLink,
    RouterLinkActive,
    CdkTrapFocus,
    BrandComponent,
    IconComponent,
    LiveIndicatorComponent,
  ],
  templateUrl: './sidebar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown.escape)': 'sidebar.close()' },
})
export class SidebarComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly sidebar = inject(SidebarService);
  private readonly jump = inject(JumpService);
  private readonly serverInfo = inject(ServerInfoService).info;

  protected readonly isAdmin = this.auth.isAdmin;
  protected readonly compact = this.sidebar.compact;
  /** The server's name and version for the footer, e.g. "Lydius 1.2.3"; empty until known. */
  protected readonly version = computed(() => {
    const info = this.serverInfo.hasValue() ? this.serverInfo.value() : undefined;
    return info ? `${info.name} ${info.version}` : '';
  });
  protected readonly drawerOpen = this.sidebar.drawerOpen;
  /** The page's own menus, each shown in place of the one before it (ADR 0046). */
  protected readonly menus = this.sidebar.menus;
  /** Which menu is shown: -1 for the main menu, else an index of `menus`. */
  protected readonly shownLevel = this.sidebar.shownLevel;
  /**
   * Whether switching menus slides. Not until the first page is shown: opening a page straight
   * away shows its menu, not the main menu sliding out of the way.
   */
  protected readonly animated = signal(false);

  /** Where the menu at `level` sits: off to the left before the shown one, to the right after it. */
  protected panelClass(level: number): string {
    const shown = this.shownLevel();
    if (level === shown) return '';
    return level < shown ? '-translate-x-full opacity-0' : 'translate-x-full opacity-0';
  }
  /** A closed drawer is off screen: keep it out of the tab order and the accessibility tree. */
  protected readonly offscreen = computed(() => !this.sidebar.isDesktop() && !this.drawerOpen());

  /** The main pages. */
  protected readonly navItems = computed<readonly NavItem[]>(() => [
    { label: 'Overview', path: '/', icon: 'home', exact: true },
    { label: 'Projects', path: '/projects', icon: 'folder', exact: false },
    { label: 'Advisories', path: '/advisories', icon: 'shield', exact: false },
  ]);

  protected switchProject(): void {
    void this.jump.open('project');
  }

  constructor() {
    const navigations = this.router.events
      .pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => this.sidebar.close());
    inject(DestroyRef).onDestroy(() => navigations.unsubscribe());

    const injector = inject(Injector);
    const startAnimating = () =>
      afterNextRender(
        // Two frames: the first page's menus are styled before transitions are turned on.
        () => requestAnimationFrame(() => requestAnimationFrame(() => this.animated.set(true))),
        { injector },
      );
    if (this.router.navigated) {
      startAnimating();
    } else {
      const first = this.router.events
        .pipe(
          filter((event) => event instanceof NavigationEnd),
          take(1),
        )
        .subscribe(startAnimating);
      inject(DestroyRef).onDestroy(() => first.unsubscribe());
    }
  }
}
