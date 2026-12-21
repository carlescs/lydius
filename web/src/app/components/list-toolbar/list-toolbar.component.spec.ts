import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ListToolbarComponent } from './list-toolbar.component';

describe('ListToolbarComponent', () => {
  let fixture: ComponentFixture<ListToolbarComponent>;
  const el = () => fixture.nativeElement as HTMLElement;

  beforeEach(() => {
    vi.useFakeTimers();
    fixture = TestBed.createComponent(ListToolbarComponent);
    fixture.componentRef.setInput('searchLabel', 'Search things');
  });

  afterEach(() => vi.useRealTimers());

  it('emits the search text once typing pauses', () => {
    const emitted: string[] = [];
    fixture.componentInstance.searchChange.subscribe((q) => emitted.push(q));
    fixture.detectChanges();

    const input = el().querySelector<HTMLInputElement>('input[type=search]')!;
    input.value = ' sql ';
    input.dispatchEvent(new Event('input'));
    vi.advanceTimersByTime(100);
    expect(emitted).toEqual([]);
    vi.advanceTimersByTime(300);

    expect(emitted).toEqual(['sql']);
  });

  it('puts the cursor in the search box on /, unless typing elsewhere', () => {
    fixture.detectChanges();
    document.body.appendChild(el());
    const input = el().querySelector<HTMLInputElement>('input[type=search]')!;

    document.body.dispatchEvent(new KeyboardEvent('keydown', { key: '/', bubbles: true }));
    expect(document.activeElement).toBe(input);

    input.blur();
    const other = document.createElement('textarea');
    document.body.appendChild(other);
    other.focus();
    other.dispatchEvent(new KeyboardEvent('keydown', { key: '/', bubbles: true }));
    expect(document.activeElement).toBe(other);

    other.remove();
    el().remove();
  });

  it('shows chips that remove their filter, and a clear action', () => {
    const removed: string[] = [];
    let cleared = 0;
    fixture.componentInstance.removeFilter.subscribe((k) => removed.push(k));
    fixture.componentInstance.clearAll.subscribe(() => cleared++);
    fixture.componentRef.setInput('activeFilters', [{ key: 'severity', label: 'High' }]);
    fixture.componentRef.setInput('summary', '3 of 10 things');
    fixture.detectChanges();

    expect(el().textContent).toContain('3 of 10 things');
    el().querySelector<HTMLButtonElement>('button[aria-label="Remove filter: High"]')!.click();
    [...el().querySelectorAll('button')].find((b) => b.textContent?.includes('Clear all'))!.click();

    expect(removed).toEqual(['severity']);
    expect(cleared).toBe(1);
  });

  it('only offers sort and group controls when given options', () => {
    fixture.detectChanges();
    expect(el().querySelector('select')).toBeNull();

    fixture.componentRef.setInput('sortOptions', [{ value: '', label: 'Severity' }]);
    fixture.componentRef.setInput('groupOptions', [{ value: 'none', label: 'None' }]);
    fixture.detectChanges();

    expect(el().querySelectorAll('select')).toHaveLength(2);
  });

  it('emits sortDirChange when the sort direction button is clicked', () => {
    const emitted: ('asc' | 'desc')[] = [];
    fixture.componentInstance.sortDirChange.subscribe((d) => emitted.push(d));
    fixture.componentRef.setInput('sortOptions', [{ value: 'severity', label: 'Severity' }]);
    fixture.componentRef.setInput('sort', 'severity');
    fixture.componentRef.setInput('sortDir', 'desc');
    fixture.detectChanges();

    el().querySelector<HTMLButtonElement>('[data-test="sort-direction"]')!.click();
    expect(emitted).toEqual(['asc']);
  });
});
