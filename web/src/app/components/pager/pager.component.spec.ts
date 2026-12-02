import { TestBed } from '@angular/core/testing';
import { PagerComponent } from './pager.component';

describe('PagerComponent', () => {
  function render(page: number, total: number, pageSize = 10) {
    const fixture = TestBed.createComponent(PagerComponent);
    fixture.componentRef.setInput('page', page);
    fixture.componentRef.setInput('pageSize', pageSize);
    fixture.componentRef.setInput('total', total);
    fixture.detectChanges();
    return fixture;
  }

  it('is hidden when everything fits on one page', () => {
    expect(render(1, 10).nativeElement.querySelector('nav')).toBeNull();
  });

  it('shows the range and emits the next page', () => {
    const fixture = render(2, 25);
    const emitted: number[] = [];
    fixture.componentInstance.pageChange.subscribe((p) => emitted.push(p));
    const element = fixture.nativeElement as HTMLElement;
    const [previous, next] = Array.from(element.querySelectorAll('button'));

    expect(element.textContent).toContain('11–20 of 25');
    next.click();
    previous.click();
    expect(emitted).toEqual([3, 1]);
  });
});
