import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';

/** What a findings list looked like when one of its findings was opened. */
export interface ListPlace {
  /** `Expand all` or `Collapse all`, the groups opened or closed since, and how much of each was loaded. */
  readonly mode: 'all' | 'none' | null;
  readonly groups: Readonly<Record<string, boolean>>;
  readonly groupLimits: Readonly<Record<string, number>>;
  readonly repeats: readonly string[];
  /** The finding that was opened, how far from the top of the window it was, and how far the page had scrolled. */
  readonly findingId: number;
  readonly top: number;
  readonly scrollY: number;
}

/** Navigation state of a link that goes back to a list, as the browser's Back does. */
export const RETURN_TO_LIST = { returnToList: true } as const;

/** Give up on a list that does not settle. */
const RESTORE_TIMEOUT_MS = 5000;
/** The page is as it was once its height has not changed for this long. */
const SETTLED_MS = 400;

/**
 * Remembers where the user was in a findings list when they opened a finding, and puts them back there when they
 * return with Back or with the finding page's link to its list (ADR 0083). Opening the list any other way starts at
 * the top. Kept in memory: it is gone after a reload.
 */
@Injectable({ providedIn: 'root' })
export class ListPlaceService {
  private readonly router = inject(Router);
  private readonly places = new Map<string, ListPlace>();

  remember(key: string, place: ListPlace): void {
    this.places.set(key, place);
  }

  /** The place in the list to return to; null when the list was not returned to. */
  placeIn(key: string): ListPlace | null {
    const navigation = this.router.lastSuccessfulNavigation();
    const returning =
      navigation?.trigger === 'popstate' || navigation?.extras.state?.['returnToList'] === true;
    return returning ? (this.places.get(key) ?? null) : null;
  }

  /**
   * Scrolls back to the place while the list loads, until it settles or the user scrolls by themselves. `row` finds
   * the finding's link, which also gets the focus back. Returns how to stop.
   */
  restoreScroll(place: ListPlace, row: () => HTMLElement | null): () => void {
    const started = performance.now();
    let settledSince = started;
    let height = 0;
    let frame = 0;
    const stop = () => {
      cancelAnimationFrame(frame);
      for (const type of USER_SCROLLS) window.removeEventListener(type, stop);
    };
    for (const type of USER_SCROLLS) {
      window.addEventListener(type, stop, { passive: true });
    }

    const step = (now: number) => {
      const page = document.documentElement.scrollHeight;
      if (page !== height) {
        height = page;
        settledSince = now;
      }
      const link = row();
      const target = link
        ? window.scrollY + link.getBoundingClientRect().top - place.top
        : place.scrollY;
      if (Math.abs(target - window.scrollY) > 1) {
        // Rows above can still take their real height, which moves the finding again.
        window.scrollTo(0, target);
        if (link) settledSince = now;
      }
      // Without the finding (dismissed, or not loaded yet) the page still has to be as long as it was.
      const reached = link !== null || page >= place.scrollY + window.innerHeight;
      if ((reached && now - settledSince >= SETTLED_MS) || now - started >= RESTORE_TIMEOUT_MS) {
        stop();
        link?.focus({ preventScroll: true });
        return;
      }
      frame = requestAnimationFrame(step);
    };
    frame = requestAnimationFrame(step);
    return stop;
  }
}

const USER_SCROLLS = ['wheel', 'touchstart', 'keydown', 'pointerdown'] as const;
