import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { GridPanel } from '../../models/panel-layout';
import { PanelGridComponent } from './panel-grid.component';

@Component({
  imports: [PanelGridComponent],
  template: `
    <app-panel-grid [(layout)]="layout" [editing]="editing()">
      <ng-template let-panel
        ><a href="#">{{ panel.id }}</a></ng-template
      >
    </app-panel-grid>
  `,
})
class HostComponent {
  readonly editing = signal(true);
  readonly layout = signal<readonly GridPanel[]>([
    { id: 'summary', x: 0, y: 0, w: 6, h: 1, hidden: false },
    { id: 'scans', x: 0, y: 1, w: 3, h: 1, hidden: false },
    { id: 'feed', x: 4, y: 1, w: 2, h: 1, hidden: false },
  ]);
}

describe('PanelGridComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  let element: HTMLElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    element = fixture.nativeElement;
  });

  afterEach(() => vi.restoreAllMocks());

  const panel = (id: string) => element.querySelector<HTMLElement>(`[data-panel="${id}"]`)!;
  const order = () =>
    [...element.querySelectorAll<HTMLElement>('[data-panel]')].map((p) => p.dataset['panel']);
  const button = (label: string) =>
    element.querySelector<HTMLButtonElement>(`button[aria-label^="${label}"]`)!;
  const cell = (id: string) => {
    const p = fixture.componentInstance.layout().find((item) => item.id === id)!;
    return [p.x, p.y, p.w, p.h].join();
  };

  function press(label: string, ...keys: string[]) {
    for (const key of keys) {
      button(label).dispatchEvent(new KeyboardEvent('keydown', { key, cancelable: true }));
      fixture.detectChanges();
    }
  }

  function pointer(label: string, type: string, clientX: number, clientY: number, pointerId = 1) {
    button(label).dispatchEvent(new PointerEvent(type, { clientX, clientY, pointerId, button: 0 }));
    fixture.detectChanges();
  }

  /** jsdom has no layout: a grid of units of 150px and rows of 160px, 20px apart. */
  function fakeBoxes(id: string, box: Partial<DOMRect>) {
    const grid = element.querySelector<HTMLElement>('[data-testid="panel-grid"]')!;
    grid.style.columnGap = grid.style.rowGap = '20px';
    vi.spyOn(grid, 'getBoundingClientRect').mockReturnValue({
      left: 0,
      top: 0,
      width: 1000,
    } as DOMRect);
    vi.spyOn(panel(id), 'getBoundingClientRect').mockReturnValue(box as DOMRect);
    vi.spyOn(window, 'scrollBy').mockImplementation(() => undefined);
  }

  it('draws the panels in reading order, without controls outside edit mode', () => {
    fixture.componentInstance.editing.set(false);
    fixture.detectChanges();

    expect(order()).toEqual(['summary', 'scans', 'feed']);
    expect(panel('feed').style.getPropertyValue('--panel-column')).toBe('5 / span 2');
    expect(panel('feed').style.getPropertyValue('--panel-row')).toBe('2 / span 1');
    expect(element.querySelector('button')).toBeNull();
    expect(element.querySelector('[inert]')).toBeNull();
  });

  it('keeps the contents inert while editing', () => {
    expect(panel('scans').querySelector('a')!.closest('[inert]')).not.toBeNull();
  });

  it('moves and resizes with the arrow keys', () => {
    press('Move Scans', 'ArrowUp');
    expect([cell('scans'), cell('summary')]).toEqual(['0,0,3,1', '0,1,6,1']);

    press('Resize Scans', 'ArrowLeft', 'ArrowDown');
    expect(cell('scans')).toBe('0,0,2,2');
    press('Move Scans', 'ArrowRight', 'Tab');
    expect(cell('scans')).toBe('2,0,2,2');
    expect(button('Resize Scans').getAttribute('aria-label')).toBe(
      'Resize Scans per day: One third, medium',
    );
  });

  it('moves a panel with the pointer, the others making room', () => {
    fakeBoxes('feed', { left: 680, top: 180, width: 320, height: 160 });

    pointer('Move Advis', 'pointerdown', 690, 190);
    pointer('Move Advis', 'pointermove', 15, 5, 2); // another finger
    expect(cell('feed')).toBe('4,1,2,1');
    pointer('Move Advis', 'pointermove', 15, 5);
    expect([cell('feed'), cell('summary')]).toEqual(['0,0,2,1', '0,1,6,1']);
    // The element stays where it was in the page, or it would lose the pointer.
    expect(order()).toEqual(['summary', 'scans', 'feed']);
    expect(panel('feed').style.transform).toBe('translate(5px, -5px)');
    expect(element.querySelector('[data-testid="drop-target"]')).not.toBeNull();
    expect(window.scrollBy).toHaveBeenCalledWith({ top: -20 });

    pointer('Move Advis', 'pointerup', 15, 5);
    expect(order()).toEqual(['feed', 'summary', 'scans']);
    expect(panel('feed').style.transform).toBe('');
    expect(element.querySelector('[data-testid="drop-target"]')).toBeNull();
    pointer('Move Advis', 'pointermove', 900, 500);
    expect(cell('feed')).toBe('0,0,2,1');
  });

  it('resizes a panel from its corner', () => {
    fakeBoxes('scans', { left: 0, top: 180, width: 490, height: 160 });

    pointer('Resize Scans', 'pointerdown', 490, 340);
    pointer('Resize Scans', 'pointermove', 650, 510);
    expect(cell('scans')).toBe('0,1,4,2');
    expect(cell('feed')).toBe('4,1,2,1');
    pointer('Resize Scans', 'pointermove', 980, 340); // worked out from where it began
    expect(cell('scans')).toBe('0,1,6,1');
    expect(cell('feed')).toBe('4,2,2,1');
    pointer('Resize Scans', 'pointerup', 980, 340);
  });

  it('hides panels and shows them again', () => {
    for (const name of ['Summary', 'Scans', 'Advisory']) {
      button(`Hide ${name}`).click();
      fixture.detectChanges();
    }
    expect(order()).toEqual([]);
    expect(element.textContent).toContain('Every panel is hidden.');

    button('Show Scans').click();
    fixture.detectChanges();
    expect(order()).toEqual(['scans']);
    expect(cell('scans')).toBe('0,0,3,1');
    expect(button('Show Scans')).toBeNull();
  });
});
