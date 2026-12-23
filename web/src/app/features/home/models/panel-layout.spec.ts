import {
  compact,
  defaultLayout,
  GridPanel,
  hidePanel,
  normalizeLayout,
  place,
  rowsFor,
  showPanel,
  sizeLabel,
  snapX,
  startsFor,
  stepWidth,
  stepX,
  widthFor,
} from './panel-layout';

const panel = (id: string, x: number, y: number, w: number, h = 1, hidden = false): GridPanel => ({
  id,
  x,
  y,
  w,
  h,
  hidden,
});
const cells = (panels: readonly GridPanel[]) =>
  Object.fromEntries(
    panels.filter((p) => !p.hidden).map((p) => [p.id, [p.x, p.y, p.w, p.h].join()]),
  );

describe('panel layout', () => {
  it('starts panels at thirds and halves, where they fit', () => {
    expect([2, 3, 4, 6].map(startsFor)).toEqual([[0, 2, 3, 4], [0, 2, 3], [0, 2], [0]]);
    expect(snapX(5, 2)).toBe(4);
    expect(snapX(1, 2)).toBe(2);
    expect(snapX(4, 6)).toBe(0);
  });

  it('steps through widths and starts, staying at the ends', () => {
    expect([stepWidth(2, -1), stepWidth(2, 1), stepWidth(4, 1), stepWidth(6, 1)]).toEqual([
      2, 3, 6, 6,
    ]);
    expect([stepX(0, 2, -1), stepX(0, 2, 1), stepX(2, 2, 1), stepX(4, 2, 1)]).toEqual([0, 2, 3, 4]);
  });

  it('turns pixels into widths and rows', () => {
    // Units of 150px and rows of 160px, 24px apart.
    expect([100, 480, 700, 2000].map((size) => widthFor(size, 150, 24))).toEqual([2, 3, 4, 6]);
    expect([10, 160, 344, 5000].map((size) => rowsFor(size, 160, 24))).toEqual([1, 1, 2, 4]);
  });

  it('names sizes', () => {
    expect(sizeLabel({ w: 4, h: 3 })).toBe('Two thirds, tall');
  });

  it('closes holes and separates panels that overlap', () => {
    const result = compact([panel('a', 0, 3, 3), panel('b', 0, 3, 6), panel('c', 3, 9, 3)]);
    expect(cells(result)).toEqual({ a: '0,0,3,1', b: '0,1,6,1', c: '3,2,3,1' });
  });

  it('pushes down what a panel lands on', () => {
    const result = place([panel('a', 0, 0, 6), panel('b', 0, 1, 6), panel('c', 0, 2, 3)], 'c', {
      y: 0,
    });
    expect(cells(result)).toEqual({ c: '0,0,3,1', a: '0,1,6,1', b: '0,2,6,1' });
  });

  it('swaps a panel with the one below it', () => {
    const result = place([panel('a', 0, 0, 6), panel('b', 0, 1, 6)], 'a', { y: 1 });
    expect(cells(result)).toEqual({ b: '0,0,6,1', a: '0,1,6,1' });
  });

  it('moves a panel left when it grows past the edge', () => {
    const result = place([panel('a', 4, 0, 2)], 'a', { w: 4, h: 9 });
    expect(cells(result)).toEqual({ a: '2,0,4,4' });
  });

  it('hides a panel and shows it again at the bottom', () => {
    const hidden = hidePanel([panel('a', 0, 0, 6), panel('b', 0, 1, 6)], 'a');
    expect(cells(hidden)).toEqual({ b: '0,0,6,1' });
    expect(cells(showPanel(hidden, 'a'))).toEqual({ b: '0,0,6,1', a: '0,1,6,1' });
  });

  it('ignores hidden panels when placing the others', () => {
    const result = place([panel('a', 0, 0, 6, 1, true), panel('b', 0, 0, 3)], 'b', { x: 3 });
    expect(cells(result)).toEqual({ b: '3,0,3,1' });
  });

  it('has a default layout without holes', () => {
    expect(compact(defaultLayout())).toEqual(defaultLayout());
    expect(normalizeLayout(undefined)).toEqual(defaultLayout());
    expect(normalizeLayout([])).toEqual(defaultLayout());
  });

  it('makes a saved layout whole', () => {
    const result = normalizeLayout([
      panel('gone', 0, 0, 6),
      panel('scans', 5, 1, 3, 9),
      panel('projects', 0, 0, 6, 1, true),
    ]);
    const { scans, summary, projects } = cells(result);
    expect(scans).toBe('3,0,3,4');
    expect(projects).toBeUndefined();
    // Panels it does not have go below, in their default order.
    expect(summary).toBe('0,4,6,1');
    expect(result.map((p) => p.id)).toEqual([
      'scans',
      'projects',
      'summary',
      'open-trend',
      'recent',
      'feed',
    ]);
  });
});
