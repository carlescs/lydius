import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PageSlideDirective } from './page-slide.directive';

@Component({
  imports: [PageSlideDirective],
  template: `<ul [appPageSlide]="page()"></ul>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class HostComponent {
  readonly page = signal(1);
}

describe('PageSlideDirective', () => {
  const animate = vi.fn(() => ({ cancel: vi.fn() }));

  function render(reducedMotion = false) {
    vi.stubGlobal('matchMedia', () => ({ matches: reducedMotion }));
    const fixture = TestBed.createComponent(HostComponent);
    const list = (fixture.nativeElement as HTMLElement).querySelector('ul')!;
    list.animate = animate as unknown as typeof list.animate;
    fixture.detectChanges();
    return (page: number) => {
      fixture.componentInstance.page.set(page);
      fixture.detectChanges();
    };
  }

  beforeEach(() => animate.mockClear());
  afterEach(() => vi.unstubAllGlobals());

  it('slides in from the side the page comes from, but not at first', () => {
    const show = render();
    expect(animate).not.toHaveBeenCalled();

    show(2);
    expect(animate).toHaveBeenLastCalledWith(
      [expect.objectContaining({ translate: '1rem' })],
      expect.anything(),
    );
    show(1);
    expect(animate).toHaveBeenLastCalledWith(
      [expect.objectContaining({ translate: '-1rem' })],
      expect.anything(),
    );
    expect(animate).toHaveBeenCalledTimes(2);
  });

  it('does not move for users who prefer reduced motion', () => {
    render(true)(2);
    expect(animate).not.toHaveBeenCalled();
  });
});
