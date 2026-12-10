import { columnPath, compactNumber, keyboardIndex, niceRange, niceTicks } from './chart-scale';

describe('chart scale', () => {
  it('picks round ticks from zero up past the maximum', () => {
    expect(niceTicks(0)).toEqual([0, 1]);
    expect(niceTicks(3)).toEqual([0, 1, 2, 3]);
    expect(niceTicks(7)).toEqual([0, 2, 4, 6, 8]);
    expect(niceTicks(10)).toEqual([0, 5, 10]);
    expect(niceTicks(1234)).toEqual([0, 500, 1000, 1500]);
  });

  it('writes numbers in full under 10,000 and compact above', () => {
    expect(compactNumber(950)).toBe('950');
    expect(compactNumber(1284)).toBe('1,284');
    expect(compactNumber(12_900)).toBe('12.9K');
    expect(compactNumber(4_200_000)).toBe('4.2M');
  });

  it('rounds the top of a column, never more than half its width or its height', () => {
    expect(columnPath(0, 0, 10, 20)).toBe('M0,20V4Q0,0 4,0H6Q10,0 10,4V20Z');
    expect(columnPath(0, 0, 4, 1)).toBe('M0,1V1Q0,0 1,0H3Q4,0 4,1V1Z');
    expect(columnPath(0, 0, 10, 0)).toBe('');
  });

  it('moves through the points with the arrow keys, Home and End', () => {
    expect(keyboardIndex('ArrowRight', undefined, 3)).toBe(0);
    expect(keyboardIndex('ArrowLeft', undefined, 3)).toBe(2);
    expect(keyboardIndex('ArrowRight', 2, 3)).toBe(2);
    expect(keyboardIndex('ArrowLeft', 0, 3)).toBe(0);
    expect(keyboardIndex('Home', 2, 3)).toBe(0);
    expect(keyboardIndex('End', 0, 3)).toBe(2);
    expect(keyboardIndex('Enter', 1, 3)).toBeUndefined();
    expect(keyboardIndex('ArrowRight', undefined, 0)).toBeUndefined();
  });

  it('picks round ticks around a range for a zoomed axis', () => {
    expect(niceRange(61.2, 76.3)).toEqual([60, 65, 70, 75, 80]);
    expect(niceRange(80.1, 81.4)).toEqual([80, 80.5, 81, 81.5]);
    expect(niceRange(50, 50)).toEqual([49, 49.5, 50, 50.5, 51]);
  });
});
