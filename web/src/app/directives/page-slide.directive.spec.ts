import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PageSlideDirective } from './page-slide.directive';

@Component({
  imports: [PageSlideDirective],
  template: `
    <div [appPageSlide]="page()">
      <ul>
        @for (item of [page()]; track item) {
          <li>Page {{ item }}</li>
        }
      </ul>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class HostComponent {
  readonly page = signal(1);
}

describe('PageSlideDirective', () => {
  const right = 'calc(100% + 2rem)';
  const left = 'calc(-100% - 2rem)';
  type FakeAnimation = Pick<Animation, 'cancel' | 'onfinish'>;
  const original = Object.getOwnPropertyDescriptor(Element.prototype, 'animate');
  /** What moved, with its keyframe and animation, in order. */
  let moves: { element: Element; translate: unknown; animation: FakeAnimation }[];

  function render(reducedMotion = false) {
    vi.stubGlobal('matchMedia', () => ({ matches: reducedMotion }));
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    return {
      show: (page: number) => {
        fixture.componentInstance.page.set(page);
        fixture.detectChanges();
      },
      lists: () => [...element.querySelectorAll('ul')].map((ul) => ul.textContent?.trim()),
      element,
    };
  }

  beforeEach(() => {
    moves = [];
    Element.prototype.animate = function (this: Element, keyframes) {
      const animation: FakeAnimation = { cancel: vi.fn(), onfinish: null };
      const [{ translate }] = keyframes as Keyframe[];
      moves.push({ element: this, translate, animation });
      return animation as Animation;
    };
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    if (original) Object.defineProperty(Element.prototype, 'animate', original);
    else delete (Element.prototype as Partial<Element>).animate;
  });

  it('slides the old page out as the new one comes in, by direction', () => {
    const { show, lists, element } = render();
    expect(moves).toEqual([]);

    show(2);
    expect(lists()).toEqual(['Page 2', 'Page 1']);
    expect(moves.map((m) => m.translate)).toEqual([right, left]);
    expect(moves[1].element.getAttribute('aria-hidden')).toBe('true');

    moves[0].animation.onfinish!.call(moves[0].animation as Animation, {} as never);
    expect(lists()).toEqual(['Page 2']);
    expect(element.querySelector<HTMLElement>('div')!.style.overflow).toBe('');

    show(1);
    expect(moves.slice(2).map((m) => m.translate)).toEqual([left, right]);
  });

  it('drops the page on its way out when the next change comes early', () => {
    const { show, lists } = render();

    show(2);
    show(3);
    expect(lists()).toEqual(['Page 3', 'Page 2']);
  });

  it('does not move for users who prefer reduced motion', () => {
    const { show, lists } = render(true);

    show(2);
    expect(moves).toEqual([]);
    expect(lists()).toEqual(['Page 2']);
  });
});
