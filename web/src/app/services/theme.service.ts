import { DOCUMENT } from '@angular/common';
import {
  computed,
  DestroyRef,
  effect,
  inject,
  Injectable,
  linkedSignal,
  signal,
} from '@angular/core';
import { isTheme, Theme } from '../models/theme.model';
import { AuthService } from './auth.service';

/** Where the last theme is kept, so `index.html` applies it before the app starts (no flash). */
export const THEME_KEY = 'lydius.theme';
const DARK_QUERY = '(prefers-color-scheme: dark)';

/**
 * The dashboard's colour theme (ADR 0027). The choice belongs to the signed-in user and is saved
 * on the server; a copy in `localStorage` keeps it on the sign-in page and while the app loads.
 * The resolved scheme goes on `<html data-theme="light|dark">`, which `styles.css` reads.
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly auth = inject(AuthService);
  private readonly root = inject(DOCUMENT).documentElement;
  private readonly systemDark = signal(false);

  /**
   * What the user chose: `system` follows the device. The signed-in user's choice wins over the
   * copy this browser kept; signed out, the last theme shown stays.
   */
  readonly theme = linkedSignal<Theme>(() => {
    const theme = this.auth.user()?.theme;
    return isTheme(theme) ? theme : readStored();
  });
  /** The scheme shown right now. */
  readonly scheme = computed<'light' | 'dark'>(() => {
    const theme = this.theme();
    if (theme !== 'system') return theme;
    return this.systemDark() ? 'dark' : 'light';
  });

  constructor() {
    const media = this.root.ownerDocument.defaultView?.matchMedia?.(DARK_QUERY);
    if (media) {
      this.systemDark.set(media.matches);
      const follow = (event: MediaQueryListEvent) => this.systemDark.set(event.matches);
      media.addEventListener('change', follow);
      inject(DestroyRef).onDestroy(() => media.removeEventListener('change', follow));
    }

    effect(() => writeStored(this.theme()));
    effect(() => {
      this.root.dataset['theme'] = this.scheme();
    });
  }

  /** Shows `theme` at once and saves it for the signed-in user; goes back if saving fails. */
  async set(theme: Theme): Promise<void> {
    const previous = this.theme();
    this.theme.set(theme);
    if (!this.auth.user()) {
      return;
    }
    try {
      await this.auth.setTheme(theme);
    } catch (error) {
      this.theme.set(previous);
      throw error;
    }
  }
}

function readStored(): Theme {
  try {
    const value = localStorage.getItem(THEME_KEY);
    return isTheme(value) ? value : 'system';
  } catch {
    return 'system'; // storage blocked
  }
}

function writeStored(theme: Theme): void {
  try {
    localStorage.setItem(THEME_KEY, theme);
  } catch {
    // storage blocked: the server still has the user's choice
  }
}
