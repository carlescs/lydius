import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FakeSwPush, provideFakeSwPush } from '../../../testing/service-worker';
import {
  deviceName,
  PUSH_ENVIRONMENT,
  PushEnvironment,
  PushNotificationsService,
} from './push-notifications.service';

describe('deviceName', () => {
  it.each([
    [
      'Mozilla/5.0 (Linux; Android 15; Pixel 9) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0 Mobile Safari/537.36',
      'Chrome on Android',
    ],
    [
      'Mozilla/5.0 (iPhone; CPU iPhone OS 18_5 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.5 Mobile/15E148 Safari/604.1',
      'Safari on iPhone',
    ],
    [
      'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0 Safari/537.36 Edg/140.0',
      'Edge on Windows',
    ],
    [
      'Mozilla/5.0 (Macintosh; Intel Mac OS X 15.5; rv:142.0) Gecko/20100101 Firefox/142.0',
      'Firefox on macOS',
    ],
    [
      'Mozilla/5.0 (Linux; Android 15; SM-S928B) AppleWebKit/537.36 (KHTML, like Gecko) SamsungBrowser/28.0 Chrome/130.0 Mobile Safari/537.36',
      'Samsung Internet on Android',
    ],
    ['something else', 'Browser'],
  ])('names %s', (userAgent, name) => {
    expect(deviceName(userAgent)).toBe(name);
  });
});

describe('PushNotificationsService', () => {
  let environment: PushEnvironment;
  let swPush: FakeSwPush;

  function setUp(enabled = true): PushNotificationsService {
    swPush = new FakeSwPush(enabled);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideFakeSwPush(swPush),
        { provide: PUSH_ENVIRONMENT, useValue: () => environment },
      ],
    });
    return TestBed.inject(PushNotificationsService);
  }

  beforeEach(() => {
    environment = {
      supported: true,
      permission: 'default',
      ios: false,
      installed: false,
      userAgent: 'Mozilla/5.0 (Linux; Android 15) Chrome/140.0 Mobile Safari/537.36',
    };
  });

  it('is available in a supporting browser with the service worker running', () => {
    expect(setUp().unavailableReason()).toBeNull();
  });

  it('explains what stops notifications', () => {
    environment = { ...environment, ios: true };
    expect(setUp().unavailableReason()).toContain('Home Screen');
    environment = { ...environment, installed: true, permission: 'denied' };
    expect(TestBed.inject(PushNotificationsService).unavailableReason()).toContain('blocked');
  });

  it('needs the service worker', () => {
    expect(setUp(false).unavailableReason()).toContain('service worker');
  });

  it('subscribes with the server key and registers the device by name', async () => {
    const service = setUp();
    const http = TestBed.inject(HttpTestingController);

    const enabling = service.enable();
    http.expectOne('/api/auth/push/key').flush({ publicKey: 'server-key' });
    await new Promise((resolve) => setTimeout(resolve));
    const register = http.expectOne('/api/auth/push/subscriptions');
    register.flush({ id: 'd1', name: 'Chrome on Android' });

    expect(await enabling).toEqual({ id: 'd1', name: 'Chrome on Android' });
    expect(swPush.requestedKey).toBe('server-key');
    expect(register.request.body).toEqual({
      endpoint: 'https://fcm.googleapis.com/fcm/send/new',
      expirationTime: null,
      keys: { p256dh: 'BPk', auth: 'au' },
      name: 'Chrome on Android',
    });
    http.verify();
  });

  it('resolves to null when the user does not allow notifications', async () => {
    const service = setUp();
    const http = TestBed.inject(HttpTestingController);
    swPush.refuseWith = new Error('Permission denied');
    environment = { ...environment, permission: 'denied' };

    const enabling = service.enable();
    http.expectOne('/api/auth/push/key').flush({ publicKey: 'server-key' });

    expect(await enabling).toBeNull();
    http.verify();
  });
});
