import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  contentChild,
  ElementRef,
  input,
  model,
  signal,
  TemplateRef,
  viewChild,
} from '@angular/core';
import { IconComponent } from '../../../../components/icon/icon.component';
import {
  byPosition,
  GRID,
  GridPanel,
  hidePanel,
  panelTitle,
  place,
  rowsFor,
  showPanel,
  sizeLabel,
  snapX,
  stepWidth,
  stepX,
  widthFor,
} from '../../models/panel-layout';

/** A panel being moved or resized by the pointer, always worked out from the layout it began with. */
interface Gesture {
  readonly kind: 'move' | 'resize';
  readonly id: string;
  readonly pointerId: number;
  readonly start: readonly GridPanel[];
  /** The panel's box and the pointer's place when it began. */
  readonly box: DOMRect;
  readonly startX: number;
  readonly startY: number;
}

/** Columns and rows an arrow key moves or resizes by. */
const ARROWS: Readonly<Record<string, readonly [number, number]>> = {
  ArrowLeft: [-1, 0],
  ArrowRight: [1, 0],
  ArrowUp: [0, -1],
  ArrowDown: [0, 1],
};

/** Pixels from the window's top (under the sticky header) and bottom where a drag scrolls the page. */
const SCROLL_EDGE = { top: 100, bottom: 60 } as const;
const SCROLL_STEP = 20;

/**
 * The overview's panels on a grid of six units and fixed-height rows; on narrower screens, one
 * column in reading order. The content is a template that draws one panel (`let-panel`). While
 * `editing`, panels can be moved by their handle, resized from their corner (both with the pointer or
 * the arrow keys), hidden, and shown again from the list below; `layout` follows (ADR 0080).
 */
@Component({
  selector: 'app-panel-grid',
  imports: [IconComponent, NgTemplateOutlet],
  templateUrl: './panel-grid.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col gap-6' },
})
export class PanelGridComponent {
  readonly layout = model.required<readonly GridPanel[]>();
  readonly editing = input(false);

  protected readonly content =
    contentChild.required<TemplateRef<{ $implicit: GridPanel }>>(TemplateRef);
  private readonly grid = viewChild.required<ElementRef<HTMLElement>>('grid');
  protected readonly panelTitle = panelTitle;
  protected readonly sizeLabel = sizeLabel;

  protected readonly gesture = signal<Gesture | undefined>(undefined);
  /** How far the panel being moved is from its cell, so it stays under the pointer. */
  private readonly offset = signal({ x: 0, y: 0 });

  /**
   * The shown panels in reading order, which phones stack them in. During a gesture they keep the
   * order it began with: moving the element under the pointer in the page would end its capture.
   */
  protected readonly panels = computed(() => {
    const shown = this.layout().filter((p) => !p.hidden);
    const start = this.gesture()?.start;
    if (!start) return shown.sort(byPosition);
    const order = new Map([...start].sort(byPosition).map((p, i) => [p.id, i]));
    return shown.sort((a, b) => order.get(a.id)! - order.get(b.id)!);
  });
  protected readonly hiddenPanels = computed(() => this.layout().filter((p) => p.hidden));
  /** The cell where the panel being moved would land. */
  protected readonly target = computed(() => {
    const gesture = this.gesture();
    return gesture?.kind === 'move' ? this.find(gesture.id) : undefined;
  });

  protected column(panel: GridPanel): string {
    return `${panel.x + 1} / span ${panel.w}`;
  }

  protected row(panel: GridPanel): string {
    return `${panel.y + 1} / span ${panel.h}`;
  }

  protected transform(panel: GridPanel): string | null {
    const { x, y } = this.offset();
    return this.target()?.id === panel.id ? `translate(${x}px, ${y}px)` : null;
  }

  protected hide(id: string): void {
    this.layout.set(hidePanel(this.layout(), id));
  }

  protected show(id: string): void {
    this.layout.set(showPanel(this.layout(), id));
  }

  protected begin(
    event: PointerEvent,
    kind: Gesture['kind'],
    id: string,
    panel: HTMLElement,
  ): void {
    if (event.button !== 0 || this.gesture()) return;
    event.preventDefault();
    const handle = event.currentTarget as HTMLElement;
    handle.focus();
    handle.setPointerCapture?.(event.pointerId);
    this.offset.set({ x: 0, y: 0 });
    this.gesture.set({
      kind,
      id,
      pointerId: event.pointerId,
      start: this.layout(),
      box: panel.getBoundingClientRect(),
      startX: event.clientX,
      startY: event.clientY,
    });
  }

  protected follow(event: PointerEvent): void {
    const gesture = this.gesture();
    if (gesture?.pointerId !== event.pointerId) return;
    if (gesture.kind === 'move') this.move(gesture, event);
    else this.resize(gesture, event);
  }

  protected end(event: PointerEvent): void {
    if (this.gesture()?.pointerId === event.pointerId) this.gesture.set(undefined);
  }

  /** The panel follows the pointer, and the others make room where it would land. */
  private move(gesture: Gesture, event: PointerEvent): void {
    const { left, top, unit, row, gapX, gapY } = this.metrics();
    // Where the panel's corner is, from the grid's.
    const x = gesture.box.left + event.clientX - gesture.startX - left;
    const y = gesture.box.top + event.clientY - gesture.startY - top;
    this.placeFrom(gesture.start, gesture.id, {
      x: snapX(x / (unit + gapX), this.find(gesture.id)!.w),
      y: Math.max(0, Math.round(y / (row + gapY))),
    });
    const cell = this.find(gesture.id)!;
    this.offset.set({ x: x - cell.x * (unit + gapX), y: y - cell.y * (row + gapY) });
    this.scrollAtEdge(event.clientY);
  }

  /** The size snaps to the widths allowed and to whole rows. */
  private resize(gesture: Gesture, event: PointerEvent): void {
    const { unit, row, gapX, gapY } = this.metrics();
    this.placeFrom(gesture.start, gesture.id, {
      w: widthFor(gesture.box.width + event.clientX - gesture.startX, unit, gapX),
      h: rowsFor(gesture.box.height + event.clientY - gesture.startY, row, gapY),
    });
  }

  protected moveByKey(event: KeyboardEvent, panel: GridPanel): void {
    const step = ARROWS[event.key];
    if (!step) return;
    event.preventDefault();
    this.placeFrom(this.layout(), panel.id, {
      x: step[0] ? stepX(panel.x, panel.w, step[0]) : panel.x,
      y: panel.y + step[1],
    });
  }

  protected resizeByKey(event: KeyboardEvent, panel: GridPanel): void {
    const step = ARROWS[event.key];
    if (!step) return;
    event.preventDefault();
    this.placeFrom(this.layout(), panel.id, {
      w: step[0] ? stepWidth(panel.w, step[0]) : panel.w,
      h: panel.h + step[1],
    });
  }

  private placeFrom(
    start: readonly GridPanel[],
    id: string,
    cell: Partial<Pick<GridPanel, 'x' | 'y' | 'w' | 'h'>>,
  ): void {
    this.layout.set(place(start, id, cell));
  }

  private find(id: string): GridPanel | undefined {
    return this.layout().find((p) => p.id === id);
  }

  /** The grid's corner, unit, row and gaps in pixels, read afresh as the window may have changed. */
  private metrics() {
    const element = this.grid().nativeElement;
    const style = getComputedStyle(element);
    const { left, top, width } = element.getBoundingClientRect();
    const gapX = Number.parseFloat(style.columnGap) || 0;
    const gapY = Number.parseFloat(style.rowGap) || 0;
    const row = Number.parseFloat(style.gridAutoRows) || 160;
    return { left, top, unit: (width - gapX * (GRID - 1)) / GRID, row, gapX, gapY };
  }

  private scrollAtEdge(clientY: number): void {
    if (clientY < SCROLL_EDGE.top) window.scrollBy({ top: -SCROLL_STEP });
    else if (clientY > window.innerHeight - SCROLL_EDGE.bottom)
      window.scrollBy({ top: SCROLL_STEP });
  }
}
