import { httpResource } from '@angular/common/http';
import { inject, Injectable, InjectionToken } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { SwPush } from '@angular/service-worker';
import { firstValueFrom, of } from 'rxjs';
import { ApiService } from '../../../services/api.service';
import { PushDevice, PushTestResult } from '../models/push-device.model';

/** What the browser offers for push notifications; read from the page's globals, replaced in specs. */
export interface PushEnvironment {
  /** `Notification` and `PushManager` exist. */
  readonly supported: boolean;
  /** `Notification.permission`. */
  readonly permission: NotificationPermission;
  /** iPhone or iPad, where only an app added to the Home Screen gets notifications. */
  readonly ios: boolean;
  /** Running as an installed app (`display-mode: standalone`). */
  readonly installed: boolean;
  readonly userAgent: string;
}

export function browserPushEnvironment(): PushEnvironment {
  const nav = globalThis.navigator;
  const userAgent = nav?.userAgent ?? '';
  const supported = 'Notification' in globalThis && 'PushManager' in globalThis;
  return {
    supported,
    permission: supported ? Notification.permission : 'default',
    // iPadOS reports itself as a Mac; touch support tells them apart.
    ios:
      /iPhone|iPad|iPod/.test(userAgent) ||
      (/Macintosh/.test(userAgent) && (nav?.maxTouchPoints ?? 0) > 1),
    installed:
      globalThis.matchMedia?.('(display-mode: standalone)').matches === true ||
      (nav as Navigator & { standalone?: boolean })?.standalone === true,
    userAgent,
  };
}

/** Reads the browser's push support each time it is called; specs provide their own. */
export const PUSH_ENVIRONMENT = new InjectionToken<() => PushEnvironment>('PUSH_ENVIRONMENT', {
  providedIn: 'root',
  factory: () => browserPushEnvironment,
});

type NamedPattern = readonly [pattern: RegExp, name: string];

/** Browsers by their mark in the user agent; the first match wins, as most also claim to be Chrome or Safari. */
const BROWSERS: readonly NamedPattern[] = [
  [/EdgA?\//, 'Edge'],
  [/SamsungBrowser\//, 'Samsung Internet'],
  [/OPR\//, 'Opera'],
  [/Firefox\/|FxiOS\//, 'Firefox'],
  [/Chrome\/|CriOS\//, 'Chrome'],
  [/Safari\//, 'Safari'],
];

/** Systems by their mark in the user agent; the first match wins, as Android also says Linux. */
const SYSTEMS: readonly NamedPattern[] = [
  [/Android/, 'Android'],
  [/iPhone|iPod/, 'iPhone'],
  [/iPad/, 'iPad'],
  [/Windows/, 'Windows'],
  [/Macintosh|Mac OS X/, 'macOS'],
  [/CrOS/, 'ChromeOS'],
  [/Linux/, 'Linux'],
];

const firstMatch = (patterns: readonly NamedPattern[], userAgent: string): string | undefined =>
  patterns.find(([pattern]) => pattern.test(userAgent))?.[1];

/** A name for this browser, such as "Chrome on Android", shown in the user's device list. */
export function deviceName(userAgent: string): string {
  const browser = firstMatch(BROWSERS, userAgent) ?? 'Browser';
  const system = firstMatch(SYSTEMS, userAgent);
  return system ? `${browser} on ${system}` : browser;
}

/**
 * Push notifications on the user's devices (ADR 0028). The browser subscribes through Angular's
 * service worker with the server's public key; the subscription is then registered with the API,
 * which sends to it when a quality gate fails. The worker shows the notification and opens the
 * analysis when it is clicked.
 */
@Injectable({ providedIn: 'root' })
export class PushNotificationsService {
  private readonly api = inject(ApiService);
  private readonly swPush = inject(SwPush);
  private readonly environment = inject(PUSH_ENVIRONMENT);

  /** This browser's subscription, if it has one (null otherwise, or while unknown). */
  readonly subscription = toSignal(this.swPush.isEnabled ? this.swPush.subscription : of(null), {
    initialValue: null,
  });

  /** Why this browser cannot get notifications right now, or null when it can. */
  unavailableReason(): string | null {
    const env = this.environment();
    if (env.ios && !env.installed) {
      return 'On iPhone and iPad, add Lydius to your Home Screen (Share → Add to Home Screen) and open it from there to turn on notifications.';
    }
    if (!env.supported) {
      return 'This browser cannot show push notifications.';
    }
    if (!this.swPush.isEnabled) {
      return 'Notifications need the dashboard’s service worker, which runs when Lydius is served over HTTPS (or on localhost) from a production build.';
    }
    if (env.permission === 'denied') {
      return 'Notifications are blocked for this site. Allow them in your browser’s site settings, then reload the page.';
    }
    return null;
  }

  /** The user's devices, oldest first. Call from an injection context. */
  devices() {
    return httpResource<PushDevice[]>(() => this.api.url('/auth/push/subscriptions'), {
      defaultValue: [],
    });
  }

  /**
   * Asks for permission, subscribes this browser and registers it. Resolves to null when the user
   * does not allow notifications.
   */
  async enable(): Promise<PushDevice | null> {
    const { publicKey } = await firstValueFrom(
      this.api.get<{ publicKey: string }>('/auth/push/key'),
    );
    let subscription: PushSubscription;
    try {
      subscription = await this.swPush.requestSubscription({ serverPublicKey: publicKey });
    } catch (error) {
      if (this.environment().permission !== 'granted') {
        return null; // The prompt was dismissed or blocked.
      }
      throw error;
    }
    return firstValueFrom(
      this.api.post<PushDevice>('/auth/push/subscriptions', {
        ...subscription.toJSON(),
        name: deviceName(this.environment().userAgent),
      }),
    );
  }

  /** Stops notifications on a device; for this browser, it also unsubscribes from the push service. */
  async remove(device: PushDevice): Promise<void> {
    if (this.isThisBrowser(device)) {
      await this.swPush.unsubscribe().catch(() => undefined);
    }
    await firstValueFrom(
      this.api.delete<void>(`/auth/push/subscriptions/${encodeURIComponent(device.id)}`),
    );
  }

  /** Sends a test notification to every device of the user. */
  test(): Promise<PushTestResult> {
    return firstValueFrom(this.api.post<PushTestResult>('/auth/push/test', {}));
  }

  isThisBrowser(device: PushDevice): boolean {
    return this.subscription()?.endpoint === device.endpoint;
  }
}
