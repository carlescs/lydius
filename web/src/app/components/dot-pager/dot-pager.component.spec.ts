import { TestBed } from '@angular/core/testing';
import { DotPagerComponent } from './dot-pager.component';

describe('DotPagerComponent', () => {
  function render(page: number, count: number) {
    const fixture = TestBed.createComponent(DotPagerComponent);
    fixture.componentRef.setInput('page', page);
    fixture.componentRef.setInput('count', count);
    fixture.componentRef.setInput('label', 'Things');
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const dots = () =>
      [...element.querySelectorAll<HTMLButtonElement>('button[aria-label^="Page"]')].map((b) =>
        b.getAttribute('aria-current')
          ? `[${b.getAttribute('aria-label')}]`
          : b.getAttribute('aria-label'),
      );
    return { fixture, element, dots };
  }

  it('is hidden with one page', () => {
    expect(render(0, 1).element.querySelector('button')).toBeNull();
  });

  it('shows a dot per page and turns pages with the dots, buttons and keys', () => {
    const { fixture, element, dots } = render(0, 3);
    const pages: number[] = [];
    fixture.componentInstance.page.subscribe((p) => pages.push(p));

    expect(dots()).toEqual(['[Page 1 of 3]', 'Page 2 of 3', 'Page 3 of 3']);
    expect(element.querySelector<HTMLButtonElement>('[aria-label="Previous page"]')!.disabled).toBe(
      true,
    );
    element.querySelector<HTMLButtonElement>('[aria-label="Page 3 of 3"]')!.click();
    fixture.detectChanges();
    expect(element.querySelector<HTMLButtonElement>('[aria-label="Next page"]')!.disabled).toBe(
      true,
    );
    element.querySelector<HTMLButtonElement>('[aria-label="Previous page"]')!.click();
    element
      .querySelector('[role=group]')!
      .dispatchEvent(new KeyboardEvent('keydown', { key: 'Home' }));
    expect(pages).toEqual([2, 1, 0]);
  });

  it('slides a window of seven dots over many pages', () => {
    const { dots } = render(6, 12);

    expect(dots()).toEqual([
      'Page 4 of 12',
      'Page 5 of 12',
      'Page 6 of 12',
      '[Page 7 of 12]',
      'Page 8 of 12',
      'Page 9 of 12',
      'Page 10 of 12',
    ]);
  });
});
