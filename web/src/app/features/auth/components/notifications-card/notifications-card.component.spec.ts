import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { clickDialogButton } from '../../../../testing/dialogs';
import { currentUser } from '../../../../testing/fixtures';
import { FakeSwPush, provideFakeSwPush } from '../../../../testing/service-worker';
import { loadSession } from '../../../../testing/session';
import { PushDevice } from '../../models/push-device.model';
import { PUSH_ENVIRONMENT, PushEnvironment } from '../../services/push-notifications.service';
import { NotificationsCardComponent } from './notifications-card.component';
import { toastMessages } from '../../../../testing/toasts';

describe('NotificationsCardComponent', () => {
  let http: HttpTestingController;
  let swPush: FakeSwPush;
  let environment: PushEnvironment;
  let fixture: ComponentFixture<NotificationsCardComponent>;
  let element: HTMLElement;

  const phone: PushDevice = {
    id: 'd1',
    name: 'Chrome on Android',
    endpoint: 'https://fcm.googleapis.com/fcm/send/phone',
    createdAt: '2026-12-01T00:00:00Z',
    lastSentAt: null,
  };

  async function render(devices: PushDevice[]): Promise<void> {
    await loadSession(http, currentUser());
    fixture = TestBed.createComponent(NotificationsCardComponent);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/auth/push/subscriptions').flush(devices);
    await fixture.whenStable();
  }

  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  }

  function button(text: string): HTMLButtonElement | undefined {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text));
  }

  beforeEach(() => {
    swPush = new FakeSwPush();
    environment = {
      supported: true,
      permission: 'default',
      ios: false,
      installed: false,
      userAgent: 'Mozilla/5.0 (Linux; Android 15) Chrome/140.0 Mobile Safari/537.36',
    };
    TestBed.configureTestingModule({
      imports: [NotificationsCardComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideFakeSwPush(swPush),
        { provide: PUSH_ENVIRONMENT, useValue: () => environment },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('turns notifications on for this device and lists it', async () => {
    await render([]);

    button('Turn on for this device')!.click();
    await settle();
    http.expectOne('/api/auth/push/key').flush({ publicKey: 'server-key' });
    await settle();
    http
      .expectOne('/api/auth/push/subscriptions')
      .flush({ ...phone, endpoint: 'https://fcm.googleapis.com/fcm/send/new' });
    await settle();
    http
      .expectOne('/api/auth/push/subscriptions')
      .flush([{ ...phone, endpoint: 'https://fcm.googleapis.com/fcm/send/new' }]);
    await settle();

    expect(toastMessages()).toContain('Notifications are on for Chrome on Android.');
    expect(element.querySelector('li')?.textContent).toContain('(this device)');
    expect(button('Turn on for this device')).toBeUndefined();
    expect(button('Send a test notification')).toBeDefined();
  });

  it('explains why this device cannot get notifications', async () => {
    environment = { ...environment, ios: true };
    await render([]);

    expect(element.querySelector('[role="note"]')?.textContent).toContain('Home Screen');
    expect(button('Turn on for this device')).toBeUndefined();
  });

  it('saves the events to notify of', async () => {
    await render([]);
    const boxes = element.querySelectorAll<HTMLInputElement>('input[type="checkbox"]');
    expect([...boxes].map((b) => b.checked)).toEqual([true, false]);

    boxes[1].click();
    const request = http.expectOne('/api/auth/preferences');

    expect(request.request.body).toEqual({ notifications: { mergeRequestGateFailed: true } });
    request.flush(
      currentUser({ notifications: { mainGateFailed: true, mergeRequestGateFailed: true } }),
    );
    await settle();
    expect(boxes[1].checked).toBe(true);
  });

  it('puts a checkbox back when saving fails', async () => {
    await render([]);
    const main = element.querySelector<HTMLInputElement>('input[type="checkbox"]')!;

    main.click();
    http
      .expectOne('/api/auth/preferences')
      .flush({ detail: 'Nope.' }, { status: 500, statusText: 'Error' });
    await settle();

    expect(main.checked).toBe(true);
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Nope.');
  });

  it('removes another device after confirming, and sends a test', async () => {
    await render([phone]);

    button('Send a test notification')!.click();
    http.expectOne('/api/auth/push/test').flush({ devices: 1, delivered: 1 });
    await settle();
    http.expectOne('/api/auth/push/subscriptions').flush([phone]);
    await settle();
    expect(toastMessages()).toContain('Test notification sent to your device.');

    button('Remove')!.click();
    await settle();
    await clickDialogButton('Stop notifications');
    await settle();
    const removal = http.expectOne('/api/auth/push/subscriptions/d1');
    expect(removal.request.method).toBe('DELETE');
    removal.flush(null);
    await settle();
    http.expectOne('/api/auth/push/subscriptions').flush([]);
    await settle();
    expect(toastMessages()).toContain('Notifications are off for Chrome on Android.');
  });

  it('turns this device off without asking and unsubscribes it', async () => {
    swPush.subscribed(phone.endpoint);
    await render([phone]);

    button('Turn off')!.click();
    await settle();
    http.expectOne('/api/auth/push/subscriptions/d1').flush(null);
    await settle();
    http.expectOne('/api/auth/push/subscriptions').flush([]);
    await settle();

    expect(swPush.subscription.value).toBeNull();
  });
});
