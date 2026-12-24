import { FindingItem } from './finding.model';
import { findingRows } from './finding-rows';

const finding = (id: number, repeatKey?: string): FindingItem => ({
  id,
  fingerprint: `f${id}`,
  ruleId: 'r',
  kind: 'Sast',
  severity: 'Low',
  filePath: `f${id}.cs`,
  line: 1,
  message: 'm',
  helpUri: null,
  isNew: false,
  repeat: repeatKey ? { key: repeatKey, count: 3, newCount: 0 } : null,
});

describe('findingRows', () => {
  const items = [finding(1), finding(2, 'k'), finding(3, 'k'), finding(4)];

  it('puts a header before each repeat and hides its findings while it is folded', () => {
    const rows = findingRows(items, () => false);

    expect(rows.map((r) => r.kind)).toEqual(['finding', 'repeat', 'finding']);
    expect(rows[1]).toMatchObject({ openKey: '|k', open: false, finding: items[1] });
  });

  it("lists an open repeat's findings under it", () => {
    const rows = findingRows(items, (key) => key === 'g|k', 'g');

    expect(rows.map((r) => (r.kind === 'finding' ? [r.finding.id, r.nested] : 'header'))).toEqual([
      [1, false],
      'header',
      [2, true],
      [3, true],
      [4, false],
    ]);
    expect(rows[1]).toMatchObject({ findings: [items[1], items[2]] });
  });
});
