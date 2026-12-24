import { JumpEntry, jumpGroup } from './jump-entries';

const entry = (label: string): JumpEntry => ({ label, icon: 'folder', link: ['/', label] });
const labels = (query: string, ...names: string[]) =>
  jumpGroup('Projects', names.map(entry), query).entries.map((e) => e.label);

describe('jumpGroup', () => {
  it('keeps every entry in order without a query', () => {
    expect(labels(' ', 'web', 'api')).toEqual(['web', 'api']);
  });

  it('puts names that start with the text first, then words that do', () => {
    expect(labels('shop', 'workshop', 'my-shop', 'Shop API', 'billing')).toEqual([
      'Shop API',
      'my-shop',
      'workshop',
    ]);
  });

  it('needs every word', () => {
    expect(labels('api shop', 'shop-api', 'shop-web')).toEqual(['shop-api']);
  });

  it('says how many it leaves out', () => {
    const group = jumpGroup('Projects', [entry('a1'), entry('a2'), entry('a3')], 'a', 2);
    expect(group.entries).toHaveLength(2);
    expect(group.more).toBe(1);
  });
});
