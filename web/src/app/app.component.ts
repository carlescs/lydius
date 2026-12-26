import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { BrandComponent } from './components/brand/brand.component';
import { HeaderComponent } from './components/header/header.component';
import { IconComponent } from './components/icon/icon.component';
import { SidebarComponent } from './components/sidebar/sidebar.component';
import { AppUpdateService } from './services/app-update.service';
import { DialogService } from './services/dialog.service';
import { JumpService } from './services/jump.service';
import { isSearchKey, isShortcutKey } from './services/keyboard';
import { AuthService } from './services/auth.service';
import { LiveUpdatesService } from './services/live-updates.service';
import { SidebarService } from './services/sidebar.service';
import { ThemeService } from './services/theme.service';
import { UnsavedChangesService } from './services/unsaved-changes.service';
import { ToastOutletComponent } from './components/toast-outlet/toast-outlet.component';

@Component({
  selector: 'app-root',
  imports: [
    ToastOutletComponent,
    RouterOutlet,
    BrandComponent,
    HeaderComponent,
    IconComponent,
    SidebarComponent,
  ],
  templateUrl: './app.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'block min-h-dvh',
    '(document:keydown)': 'onKeydown($event)',
    '(window:beforeunload)': 'onBeforeUnload($event)',
  },
})
export class AppComponent {
  /** Navigation is only for signed-in users (ADR 0015); setup and sign-in get the brand panel. */
  private readonly auth = inject(AuthService);
  /** Nothing is shown until the session is known, so signed-in users never see the sign-in layout flash by. */
  protected readonly loaded = this.auth.loaded;
  protected readonly user = this.auth.user;
  protected readonly compact = inject(SidebarService).compact;
  protected readonly update = inject(AppUpdateService);
  /** Keeps pages fresh while signed in: connects to the server's live updates (ADR 0056). */
  private readonly live = inject(LiveUpdatesService);
  /** Applies the user's theme from the start, on every page. */
  private readonly theme = inject(ThemeService);
  /**
   * The skip link moves focus to the page itself, past the sidebar and header; a plain `#main` link
   * would make the router leave the page.
   */
  private readonly dialogs = inject(DialogService);
  private readonly jump = inject(JumpService);
  private readonly unsaved = inject(UnsavedChangesService);

  /** Once signed in, Ctrl+K searches and `?` lists the keyboard shortcuts. */
  protected onKeydown(event: KeyboardEvent): void {
    if (this.user() && isSearchKey(event)) {
      event.preventDefault();
      void this.jump.open();
      return;
    }
    if (event.key !== '?' || !this.user() || !isShortcutKey(event)) return;
    event.preventDefault();
    this.dialogs.showShortcuts();
  }

  /** Closing or reloading the tab: the browser asks first while there are unsaved changes. */
  protected onBeforeUnload(event: Event): void {
    if (this.user() && this.unsaved.hasChanges()) event.preventDefault();
  }

  private readonly router = inject(Router);
  /**
   * Tables and charts use the width of a wide screen, so file paths wrap less; settings and the account are
   * forms, easier to read narrow.
   */
  protected readonly wide = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => !/^\/(settings|account)\b/.test(event.urlAfterRedirects)),
    ),
    { initialValue: false },
  );

  protected skipToMain(event: Event, main: HTMLElement): void {
    event.preventDefault();
    main.focus();
  }

  protected readonly highlights = [
    'Static analysis for C#, TypeScript, Java and Go',
    'Vulnerable npm, NuGet and Maven dependencies',
    'Leaked secrets and keys',
    'Quality gates on every pull request',
  ];
}
