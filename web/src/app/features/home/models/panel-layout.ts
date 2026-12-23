import { OverviewPanelLayout } from '../../../models/session.model';

/** Panels of the overview page. Their ids are what the server stores for each user (ADR 0080). */
export type PanelId = 'summary' | 'projects' | 'open-trend' | 'scans' | 'recent' | 'feed';

/**
 * Units across the grid on wide screens. Panels are a third, a half, two thirds or the whole of it,
 * so a row holds three thirds, two halves, a third and two thirds, or one panel.
 */
export const GRID = 6;
/** Widths a panel can have, in units: 1/3, 1/2, 2/3 and full. */
export const WIDTHS: readonly number[] = [2, 3, 4, 6];
/** The most rows one panel can span. */
export const MAX_ROWS = 4;

/** A panel placed on the grid: column and row from 0, width in units and height in rows. */
export type GridPanel = OverviewPanelLayout;

export interface PanelDefinition {
  readonly id: PanelId;
  readonly title: string;
  readonly x: number;
  readonly y: number;
  readonly w: number;
  readonly h: number;
}

/** Every panel with its default place and size: the layout of a user who never customised it. */
export const PANELS: readonly PanelDefinition[] = [
  { id: 'summary', title: 'Summary', x: 0, y: 0, w: 6, h: 1 },
  { id: 'projects', title: 'Projects', x: 0, y: 1, w: 6, h: 3 },
  { id: 'open-trend', title: 'Open over time', x: 0, y: 4, w: 3, h: 2 },
  { id: 'scans', title: 'Scans per day', x: 3, y: 4, w: 3, h: 2 },
  { id: 'recent', title: 'Recent analyses', x: 0, y: 6, w: 3, h: 3 },
  { id: 'feed', title: 'Vulnerability feed', x: 3, y: 6, w: 3, h: 3 },
];

const DEFINITIONS = new Map<string, PanelDefinition>(PANELS.map((p) => [p.id, p]));
const WIDTH_NAMES: Readonly<Record<number, string>> = {
  2: 'One third',
  3: 'Half',
  4: 'Two thirds',
  6: 'Full width',
};
const HEIGHT_NAMES = ['short', 'medium', 'tall', 'extra tall'];

export function panelTitle(id: string): string {
  return DEFINITIONS.get(id)?.title ?? id;
}

/** "Two thirds, tall". */
export function sizeLabel(panel: Pick<GridPanel, 'w' | 'h'>): string {
  return `${WIDTH_NAMES[panel.w]}, ${HEIGHT_NAMES[panel.h - 1]}`;
}

/**
 * Where a panel `w` units wide can start: at the left, a third, the half or two thirds, as long as
 * it still fits, so a third can follow a half and a half a third.
 */
export function startsFor(w: number): number[] {
  return [0, 2, 3, 4].filter((start) => start + w <= GRID);
}

/** The value nearest to `target`, the larger on a tie. */
function nearest(values: readonly number[], target: number): number {
  return values.reduce((best, value) => {
    const difference = Math.abs(value - target) - Math.abs(best - target);
    return difference < 0 || (difference === 0 && value > best) ? value : best;
  });
}

/** The value `step` places after the one nearest to `current`, staying at the ends. */
function stepIn(values: readonly number[], current: number, step: number): number {
  const index = values.indexOf(nearest(values, current)) + step;
  return values[clamp(index, 0, values.length - 1)];
}

function clamp(value: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, Math.round(value)));
}

/** The allowed width nearest to `w` units. */
export function snapWidth(w: number): number {
  return nearest(WIDTHS, w);
}

/** The allowed start nearest to `x` for a panel `w` units wide, keeping it on the grid. */
export function snapX(x: number, w: number): number {
  return nearest(startsFor(w), x);
}

/** The next wider (`step` 1) or narrower (-1) width. */
export function stepWidth(w: number, step: number): number {
  return stepIn(WIDTHS, w, step);
}

/** The next start to the right (`step` 1) or left (-1) for a panel `w` units wide. */
export function stepX(x: number, w: number, step: number): number {
  return stepIn(startsFor(w), x, step);
}

/** The width for a panel resized to `size` pixels, on units of `unit` pixels with `gap` between them. */
export function widthFor(size: number, unit: number, gap: number): number {
  return snapWidth((size + gap) / (unit + gap));
}

/** The rows for a panel resized to `size` pixels, on rows of `row` pixels with `gap` between them. */
export function rowsFor(size: number, row: number, gap: number): number {
  return clamp((size + gap) / (row + gap), 1, MAX_ROWS);
}

export function collides(a: GridPanel, b: GridPanel): boolean {
  return a.id !== b.id && a.x < b.x + b.w && b.x < a.x + a.w && a.y < b.y + b.h && b.y < a.y + a.h;
}

/** Top to bottom, then left to right: the order panels are read in, and stacked in on narrow screens. */
export function byPosition(a: GridPanel, b: GridPanel): number {
  return a.y - b.y || a.x - b.x;
}

/**
 * Slides every shown panel up as far as it goes, so the grid has no holes, and puts one that
 * overlaps another below it. Panels are taken top to bottom, so the one above keeps its place.
 * Hidden panels take no room and keep their values.
 */
export function compact(panels: readonly GridPanel[]): GridPanel[] {
  const placed = new Map<string, GridPanel>();
  const free = (panel: GridPanel) => ![...placed.values()].some((other) => collides(panel, other));
  for (const panel of panels.filter((p) => !p.hidden).sort(byPosition)) {
    let y = panel.y;
    while (!free({ ...panel, y })) y++;
    while (y > 0 && free({ ...panel, y: y - 1 })) y--;
    placed.set(panel.id, { ...panel, y });
  }
  return panels.map((p) => placed.get(p.id) ?? p);
}

type Draft = { -readonly [K in keyof GridPanel]: GridPanel[K] };

/** Moves panels that overlap `moved` below it, and in turn those that they now overlap. */
function pushDown(panels: readonly Draft[], moved: Draft): void {
  for (const other of [...panels].sort(byPosition)) {
    if (!collides(other, moved)) continue;
    other.y = moved.y + moved.h;
    pushDown(panels, other);
  }
}

/**
 * Moving down onto a panel swaps the two: that panel goes above, where it fits, rather than below,
 * from where it would float straight back up and undo the move.
 */
function liftAbove(panels: readonly Draft[], moved: Draft): void {
  for (const other of panels.filter((p) => collides(p, moved)).sort(byPosition)) {
    const above = { ...other, y: moved.y - other.h };
    if (above.y >= 0 && !panels.some((p) => collides(above, p))) other.y = above.y;
  }
}

/**
 * Places a shown panel at `x`/`y` with `w`/`h` (each kept on the grid), makes room for it where it
 * lands, then closes the holes.
 */
export function place(
  panels: readonly GridPanel[],
  id: string,
  cell: Partial<Pick<GridPanel, 'x' | 'y' | 'w' | 'h'>>,
): GridPanel[] {
  const next: Draft[] = panels.map((p) => ({ ...p }));
  const shown = next.filter((p) => !p.hidden);
  const item = shown.find((p) => p.id === id);
  if (!item) return next;
  const from = item.y;
  item.w = snapWidth(cell.w ?? item.w);
  item.h = clamp(cell.h ?? item.h, 1, MAX_ROWS);
  item.x = snapX(cell.x ?? item.x, item.w);
  item.y = Math.max(0, cell.y ?? item.y);
  if (item.y > from) liftAbove(shown, item);
  pushDown(shown, item);
  return compact(next);
}

/** The first row below every shown panel. */
function bottom(panels: readonly GridPanel[]): number {
  return Math.max(0, ...panels.filter((p) => !p.hidden).map((p) => p.y + p.h));
}

/** Puts a hidden panel back on the grid, below everything else. */
export function showPanel(panels: readonly GridPanel[], id: string): GridPanel[] {
  const y = bottom(panels);
  return compact(panels.map((p) => (p.id === id ? { ...p, hidden: false, x: 0, y } : p)));
}

/** Takes a panel off the grid; the others close up over it. */
export function hidePanel(panels: readonly GridPanel[], id: string): GridPanel[] {
  return compact(panels.map((p) => (p.id === id ? { ...p, hidden: true } : p)));
}

export function defaultLayout(): GridPanel[] {
  return PANELS.map(({ id, x, y, w, h }) => ({ id, x, y, w, h, hidden: false }));
}

/**
 * The saved layout made whole: panels this version does not know are dropped, and those added since
 * it was saved go at the bottom with their default size. Sizes and places are kept on the grid
 * and nothing overlaps, so an old or odd layout never breaks the page.
 */
export function normalizeLayout(saved: readonly GridPanel[] | undefined): GridPanel[] {
  if (!saved?.length) return defaultLayout();
  const known = saved
    .filter((p) => DEFINITIONS.has(p.id))
    .map((p): GridPanel => {
      const w = snapWidth(p.w);
      const h = clamp(p.h, 1, MAX_ROWS);
      return { ...p, x: snapX(p.x, w), y: Math.max(0, p.y), w, h };
    });
  const end = bottom(known);
  const added = defaultLayout()
    .filter((p) => !known.some((k) => k.id === p.id))
    .map((p) => ({ ...p, y: end + p.y }));
  return compact([...known, ...added]);
}
