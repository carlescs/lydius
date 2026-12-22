import { HttpClient, httpResource, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PagedResult } from '../../models/analysis.model';
import { createInfiniteList } from './infinite-list';

interface Item {
  readonly id: number;
}

@Component({ template: '' })
class HostComponent {
  readonly filter = signal('a');
  readonly enabled = signal(true);
  readonly list = createInfiniteList<PagedResult<Item>, string>(
    (page) =>
      httpResource<PagedResult<Item>>(() =>
        this.enabled()
          ? { url: '/api/items', params: { q: this.filter(), page: page() } }
          : undefined,
      ),
    { resetKey: this.filter, enabled: this.enabled },
  );
}

describe('createInfiniteList', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(HttpClient);
  });

  afterEach(() => http.verify());

  it('accumulates pages and resets when the key changes', async () => {
    const fixture = TestBed.createComponent(HostComponent);
    const comp = fixture.componentInstance;
    fixture.detectChanges();
    TestBed.tick();

    http.expectOne('/api/items?q=a&page=1').flush({
      items: [{ id: 1 }, { id: 2 }],
      total: 4,
      page: 1,
      pageSize: 2,
    });
    await fixture.whenStable();

    expect(comp.list.items()).toEqual([{ id: 1 }, { id: 2 }]);
    expect(comp.list.hasMore()).toBe(true);

    comp.list.loadMore();
    TestBed.tick();
    http.expectOne('/api/items?q=a&page=2').flush({
      items: [{ id: 3 }, { id: 4 }],
      total: 4,
      page: 2,
      pageSize: 2,
    });
    await fixture.whenStable();

    expect(comp.list.items()).toEqual([{ id: 1 }, { id: 2 }, { id: 3 }, { id: 4 }]);
    expect(comp.list.hasMore()).toBe(false);

    comp.filter.set('b');
    TestBed.tick();
    expect(comp.list.page()).toBe(1);
    http.expectOne('/api/items?q=b&page=1').flush({
      items: [{ id: 10 }],
      total: 1,
      page: 1,
      pageSize: 2,
    });
    await fixture.whenStable();

    expect(comp.list.items()).toEqual([{ id: 10 }]);
  });

  it('keeps existing items visible when loading more fails and retries', async () => {
    const fixture = TestBed.createComponent(HostComponent);
    const comp = fixture.componentInstance;
    fixture.detectChanges();
    TestBed.tick();

    http.expectOne('/api/items?q=a&page=1').flush({
      items: [{ id: 1 }],
      total: 3,
      page: 1,
      pageSize: 1,
    });
    await fixture.whenStable();

    comp.list.loadMore();
    TestBed.tick();
    http.expectOne('/api/items?q=a&page=2').flush('', { status: 500, statusText: 'Error' });
    await fixture.whenStable();

    expect(comp.list.items()).toEqual([{ id: 1 }]);
    expect(comp.list.initialError()).toBeUndefined();
    expect(comp.list.loadMoreError()).toBeTruthy();

    // Scrolling on must not skip the failed page.
    comp.list.loadMore();
    TestBed.tick();
    expect(comp.list.page()).toBe(2);

    comp.list.retry();
    TestBed.tick();
    http.expectOne('/api/items?q=a&page=2').flush({
      items: [{ id: 2 }],
      total: 3,
      page: 2,
      pageSize: 1,
    });
    await fixture.whenStable();

    expect(comp.list.items()).toEqual([{ id: 1 }, { id: 2 }]);
    expect(comp.list.loadMoreError()).toBeUndefined();
  });
});
