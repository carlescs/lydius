import { HttpResourceRef } from '@angular/common/http';
import { computed, linkedSignal, Signal } from '@angular/core';
import { PagedResult } from '../../models/analysis.model';

export interface InfiniteListOptions<K> {
  /**
   * Key representing the current query/filter without page. When it changes, the loaded page
   * resets to 1 and accumulated items clear once page 1 arrives (or immediately when disabled).
   */
  readonly resetKey: Signal<K>;
  /**
   * Optional predicate to check if a resource is enabled (e.g. an id is defined).
   * When omitted, resets only clear items on the next page-1 response.
   */
  readonly enabled?: Signal<boolean>;
}

export interface InfiniteList<T, R extends PagedResult<T>> {
  /** Current page to request. Pass this signal into the service's `httpResource`. */
  readonly page: Signal<number>;
  /** Accumulated items across all loaded pages. */
  readonly items: Signal<readonly T[]>;
  /** Latest full page response (for facets, coverage totals, etc.). */
  readonly latest: Signal<R | undefined>;
  /** Total items reported by the server. */
  readonly total: Signal<number>;
  /** True when more pages are available on the server. */
  readonly hasMore: Signal<boolean>;
  /** True while loading page 1 with no items yet. */
  readonly isInitialLoading: Signal<boolean>;
  /** True while loading page > 1 with existing items still visible. */
  readonly isLoadingMore: Signal<boolean>;
  /** Error from loading page 1 (when no items have loaded yet). */
  readonly initialError: Signal<unknown>;
  /** Error from loading page > 1 (when previous pages are already visible). */
  readonly loadMoreError: Signal<unknown>;
  /** Requests the next page if `hasMore()`, not currently loading and the last page did not fail. */
  loadMore(): void;
  /** Retries the failed page request. */
  retry(): void;
  /** Loads the list again from its first page, once items were taken out of it. */
  reload(): void;
}

/**
 * Accumulates pages from an `httpResource<PagedResult<T>>` into a single continuous list for
 * infinite scrolling, resetting back to page 1 whenever `resetKey` changes.
 */
export function createInfiniteList<R extends PagedResult<unknown>, K>(
  resourceFactory: (page: Signal<number>) => HttpResourceRef<R | undefined>,
  options: InfiniteListOptions<K>,
): InfiniteList<R['items'][number], R> {
  type T = R['items'][number];
  const page = linkedSignal<K, number>({
    source: options.resetKey,
    computation: () => 1,
  });

  const resource = resourceFactory(page);

  const state = linkedSignal<
    { key: K; enabled: boolean; value: R | undefined; requestedPage: number },
    { key: K; items: readonly T[]; latest: R | undefined; loadedPages: number }
  >({
    source: () => ({
      key: options.resetKey(),
      enabled: options.enabled ? options.enabled() : true,
      value: resource.hasValue() ? resource.value() : undefined,
      requestedPage: page(),
    }),
    computation: (src, prev) => {
      const sameKey = prev !== undefined && Object.is(prev.value.key, src.key);
      if (!src.enabled) {
        return { key: src.key, items: [], latest: undefined, loadedPages: 0 };
      }
      if (!src.value) {
        return sameKey
          ? prev.value
          : { key: src.key, items: [], latest: undefined, loadedPages: 0 };
      }
      const res = src.value;
      // Ignore stale responses from a previous page or previous key.
      if (res.page !== src.requestedPage) {
        return sameKey
          ? prev.value
          : { key: src.key, items: [], latest: undefined, loadedPages: 0 };
      }
      if (res.page === 1 || !sameKey) {
        return {
          key: src.key,
          items: res.items,
          latest: res,
          loadedPages: 1,
        };
      }
      // If a live reload refreshed the current page, replace its slice rather than duplicating.
      const prevItems = prev.value.items;
      const offset = (res.page - 1) * res.pageSize;
      const nextItems =
        offset <= prevItems.length
          ? [...prevItems.slice(0, offset), ...res.items]
          : [...prevItems, ...res.items];
      return {
        key: src.key,
        items: nextItems,
        latest: res,
        loadedPages: Math.max(prev.value.loadedPages, res.page),
      };
    },
  });

  const items = computed(() => state().items);
  const latest = computed(() => state().latest);
  const total = computed(() => latest()?.total ?? 0);
  const hasMore = computed(() => {
    const res = latest();
    if (!res) return false;
    return items().length < res.total && res.items.length > 0;
  });

  const isInitialLoading = computed(() => resource.isLoading() && items().length === 0);
  const isLoadingMore = computed(() => resource.isLoading() && items().length > 0);
  const initialError = computed(() => (items().length === 0 ? resource.error() : undefined));
  const loadMoreError = computed(() => (items().length > 0 ? resource.error() : undefined));

  return {
    page,
    items,
    latest,
    total,
    hasMore,
    isInitialLoading,
    isLoadingMore,
    initialError,
    loadMoreError,
    loadMore() {
      // After a failed page only `retry` continues: asking for the next one would skip its items.
      if (hasMore() && !resource.isLoading() && !resource.error()) {
        page.update((p) => p + 1);
      }
    },
    retry() {
      resource.reload();
    },
    reload() {
      if (page() > 1) page.set(1);
      else resource.reload();
    },
  };
}
