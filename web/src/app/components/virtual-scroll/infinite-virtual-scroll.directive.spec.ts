import { ScrollingModule } from '@angular/cdk/scrolling';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { InfiniteVirtualScrollDirective } from './infinite-virtual-scroll.directive';

@Component({
  imports: [ScrollingModule, InfiniteVirtualScrollDirective],
  template: `
    <cdk-virtual-scroll-viewport
      scrollWindow
      [itemSize]="50"
      [minBufferPx]="100"
      [maxBufferPx]="200"
      appInfiniteVirtualScroll
      [hasMore]="hasMore()"
      [loading]="loading()"
      (loadMore)="loadMoreCalls = loadMoreCalls + 1"
    >
      <table>
        <tbody>
          <tr *cdkVirtualFor="let item of items(); trackBy: trackById">
            <td>{{ item.id }}</td>
          </tr>
        </tbody>
      </table>
    </cdk-virtual-scroll-viewport>
  `,
})
class HostComponent {
  readonly items = signal(Array.from({ length: 100 }, (_, i) => ({ id: i + 1 })));
  readonly hasMore = signal(false);
  readonly loading = signal(false);
  loadMoreCalls = 0;

  readonly trackById = (_: number, item: { id: number }) => item.id;
}

describe('CDK virtual scroll with InfiniteVirtualScrollDirective', () => {
  it('renders only a virtualized slice of rows inside a table', async () => {
    Object.defineProperty(window, 'innerHeight', { value: 500, configurable: true });
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    await new Promise((r) => setTimeout(r, 50));
    fixture.detectChanges();

    const rows = (fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr');
    expect(rows.length).toBeGreaterThan(0);
    expect(rows.length).toBeLessThan(100);
  });

  it('follows the height of the rows, which the viewport renders after the directive', () => {
    const observed: Element[] = [];
    vi.stubGlobal(
      'ResizeObserver',
      class {
        observe(element: Element) {
          observed.push(element);
        }
        unobserve() {}
        disconnect() {}
      },
    );
    try {
      TestBed.createComponent(HostComponent).detectChanges();
      expect(observed.some((e) => e.classList.contains('cdk-virtual-scroll-content-wrapper'))).toBe(
        true,
      );
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('emits loadMore when all loaded items fit within the rendered range', async () => {
    Object.defineProperty(window, 'innerHeight', { value: 500, configurable: true });
    const fixture = TestBed.createComponent(HostComponent);
    fixture.componentInstance.items.set([{ id: 1 }, { id: 2 }]);
    fixture.componentInstance.hasMore.set(true);
    fixture.detectChanges();
    await new Promise((r) => setTimeout(r, 50));
    fixture.detectChanges();

    expect(fixture.componentInstance.loadMoreCalls).toBeGreaterThan(0);
  });
});
