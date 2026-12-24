import { FindingItem } from './finding.model';
import { FindingSelection } from './finding-selection';

const finding = (id: number, dismissed = false) =>
  ({ id, dismissal: dismissed ? {} : null }) as unknown as FindingItem;

describe('FindingSelection', () => {
  it('ticks and unticks findings, several at a time', () => {
    const selection = new FindingSelection();
    const list = [finding(1), finding(2), finding(3)];

    selection.set(list.slice(0, 2), true);
    expect(selection.all()).toEqual([1, 2]);
    expect(selection.stateOf(list)).toBe('some');
    expect(selection.stateOf([list[2]])).toBe('none');

    selection.set(list, true);
    expect(selection.stateOf(list)).toBe('all');
    selection.set([list[0]], false);
    expect(selection.count()).toBe(2);
    selection.clear();
    expect(selection.count()).toBe(0);
  });

  it('leaves dismissed findings out', () => {
    const selection = new FindingSelection();
    selection.set([finding(1), finding(2, true)], true);

    expect(selection.all()).toEqual([1]);
    expect(selection.stateOf([finding(1), finding(2, true)])).toBe('all');
    expect(selection.stateOf([finding(2, true)])).toBeNull();
  });
});
