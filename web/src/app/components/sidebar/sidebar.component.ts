import { CdkTrapFocus } from '@angular/cdk/a11y';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { SidebarService } from '../../services/sidebar.service';
import { BrandComponent } from '../brand/brand.component';
import { IconComponent, IconName } from '../icon/icon.component';

interface NavItem {
  readonly label: string;
  readonly path: string;
  readonly icon: IconName;
  readonly exact: boolean;
}

/**
 * The app's navigation. From the `lg` breakpoint a sidebar beside the page, collapsible to icons;
 * below it a drawer over the page opened from the top bar. Shown to signed-in users only (see
 * AppComponent). A page with its own menu (a project's pages) slides it in over the main menu,
 * with a way back to each.
 */
@Component({
  selector: 'app-sidebar',
  imports: [RouterLink, RouterLinkActive, CdkTrapFocus, BrandComponent, IconComponent],
  templateUrl: './sidebar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown.escape)': 'sidebar.close()' },
})
export class SidebarComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly sidebar = inject(SidebarService);

  protected readonly isAdmin = this.auth.isAdmin;
  protected readonly compact = this.sidebar.compact;
  protected readonly drawerOpen = this.sidebar.drawerOpen;
  /** The page's own menu, shown in place of the main one while `menuShown` (ADR 0046). */
  protected readonly menu = this.sidebar.menu;
  protected readonly menuShown = computed(() => !!this.menu() && this.sidebar.menuShown());
  /** A closed drawer is off screen: keep it out of the tab order and the accessibility tree. */
  protected readonly offscreen = computed(() => !this.sidebar.isDesktop() && !this.drawerOpen());

  protected readonly navItems: readonly NavItem[] = [
    { label: 'Overview', path: '/', icon: 'home', exact: true },
    { label: 'Projects', path: '/projects', icon: 'folder', exact: false },
  ];

  constructor() {
    const navigations = this.router.events
      .pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => this.sidebar.close());
    inject(DestroyRef).onDestroy(() => navigations.unsubscribe());
  }
}
