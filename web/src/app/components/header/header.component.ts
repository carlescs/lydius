import { CdkConnectedOverlay, CdkOverlayOrigin, ConnectedPosition } from '@angular/cdk/overlay';
import {
  ChangeDetectionStrategy,
  computed,
  Component,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { JumpService } from '../../services/jump.service';
import { commandKey } from '../../services/keyboard';
import { LiveUpdatesService } from '../../services/live-updates.service';
import { SidebarService } from '../../services/sidebar.service';
import { BrandComponent } from '../brand/brand.component';
import { IconComponent } from '../icon/icon.component';

const POSITIONS: ConnectedPosition[] = [
  { originX: 'end', originY: 'bottom', overlayX: 'end', overlayY: 'top', offsetY: 6 },
  { originX: 'end', originY: 'top', overlayX: 'end', overlayY: 'bottom', offsetY: -6 },
];

/** Up to two initials for a user badge: first and last word ("Ada Lovelace" → "AL", "ada" → "A"). */
export function initialsOf(name: string): string {
  const words = name
    .trim()
    .split(/[\s._-]+/)
    .filter(Boolean);
  if (words.length === 0) {
    return '?';
  }
  const first = [...words[0]][0];
  const last = words.length > 1 ? [...words.at(-1)!][0] : '';
  return (first + last).toUpperCase();
}

/**
 * The app's top bar for signed-in users: on smaller screens it holds the navigation drawer toggle
 * and brand; on every screen size it has the search (ADR 0084) and right-aligns the user badge,
 * which opens a menu with account settings and sign-out.
 */
@Component({
  selector: 'app-header',
  imports: [RouterLink, CdkConnectedOverlay, CdkOverlayOrigin, BrandComponent, IconComponent],
  templateUrl: './header.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HeaderComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly sidebar = inject(SidebarService);
  protected readonly live = inject(LiveUpdatesService);

  private readonly menuButton = viewChild.required<ElementRef<HTMLButtonElement>>('menuButton');
  private readonly menuTrigger = viewChild<ElementRef<HTMLButtonElement>>('menuTrigger');

  protected readonly jump = inject(JumpService);
  /** The key that opens the search, as this keyboard names it. */
  protected readonly searchKey = commandKey() + ' K';

  protected readonly user = this.auth.user;
  protected readonly drawerOpen = this.sidebar.drawerOpen;
  protected readonly initials = computed(() => {
    const user = this.user();
    return user ? initialsOf(user.displayName || user.userName) : '';
  });
  protected readonly menuOpen = signal(false);
  protected readonly positions = POSITIONS;

  constructor() {
    const navigations = this.router.events
      .pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => this.menuOpen.set(false));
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

  protected toggleMenu(): void {
    this.menuOpen.update((open) => !open);
  }

  protected closeMenu(restoreFocus = false): void {
    if (!this.menuOpen()) {
      return;
    }
    this.menuOpen.set(false);
    if (restoreFocus) {
      this.menuTrigger()?.nativeElement.focus();
    }
  }

  protected async signOut(): Promise<void> {
    this.menuOpen.set(false);
    await this.auth.signOut();
    await this.router.navigateByUrl('/sign-in');
  }
}
