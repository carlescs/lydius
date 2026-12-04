import { TestBed } from '@angular/core/testing';
import { FakeSwUpdate, provideFakeSwUpdate } from '../testing/service-worker';
import { AppUpdateService } from './app-update.service';

describe('AppUpdateService', () => {
  function create(fake: FakeSwUpdate): AppUpdateService {
    TestBed.configureTestingModule({ providers: [provideFakeSwUpdate(fake)] });
    const service = TestBed.inject(AppUpdateService);
    vi.spyOn(service, 'reload').mockImplementation(() => undefined);
    return service;
  }

  it('is ready once a new version has been downloaded', () => {
    const fake = new FakeSwUpdate();
    const service = create(fake);

    fake.versionUpdates.next({ type: 'VERSION_DETECTED', version: { hash: 'new' } });
    expect(service.ready()).toBe(false);

    fake.announceNewVersion();
    expect(service.ready()).toBe(true);
  });

  it('reloads when the cached version can no longer be served', () => {
    const fake = new FakeSwUpdate();
    const service = create(fake);

    fake.unrecoverable.next({ type: 'UNRECOVERABLE_STATE', reason: 'gone' });

    expect(service.reload).toHaveBeenCalled();
  });

  it('does nothing without a service worker', () => {
    const fake = new FakeSwUpdate(false);
    const service = create(fake);

    fake.announceNewVersion();

    expect(service.ready()).toBe(false);
  });
});
