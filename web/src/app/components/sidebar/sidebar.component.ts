import { CdkTrapFocus } from '@angular/cdk/a11y';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  viewChild,
} from '@angular/core';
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
 * below it a top bar whose menu button opens the sidebar as a drawer over the page. Shown to
 * signed-in users only (see AppComponent).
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

  private readonly menuButton = viewChild.required<ElementRef<HTMLButtonElement>>('menuButton');

  protected readonly user = this.auth.user;
  protected readonly compact = this.sidebar.compact;
  protected readonly drawerOpen = this.sidebar.drawerOpen;
  /** A closed drawer is off screen: keep it out of the tab order and the accessibility tree. */
  protected readonly offscreen = computed(() => !this.sidebar.isDesktop() && !this.drawerOpen());

  protected readonly navItems = computed<readonly NavItem[]>(() => [
    { label: 'Overview', path: '/', icon: 'home', exact: true },
    { label: 'Projects', path: '/projects', icon: 'folder', exact: false },
    ...(this.auth.isAdmin()
      ? [{ label: 'Settings', path: '/settings', icon: 'settings' as const, exact: false }]
      : []),
  ]);

  constructor() {
    const navigations = this.router.events
      .pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => this.sidebar.close());
    inject(DestroyRef).onDestroy(() => navigations.unsubscribe());

    // The focus trap moves focus into the drawer when it opens; give it back when it closes.
    let wasOpen = false;
    effect(() => {
      const open = this.drawerOpen();
      if (wasOpen && !open && !this.sidebar.isDesktop()) {
        this.menuButton().nativeElement.focus();
      }
      wasOpen = open;
    });
  }

  protected async signOut(): Promise<void> {
    await this.auth.signOut();
    await this.router.navigateByUrl('/sign-in');
  }
}
