import { FindingItem } from './finding.model';
import { effectiveGroupBy, groupFindings } from './finding-groups';

const finding = (over: Partial<FindingItem>): FindingItem => ({
  id: 1,
  fingerprint: 'f',
  ruleId: 'r1',
  kind: 'Sast',
  severity: 'Low',
  filePath: 'a.cs',
  line: 1,
  message: 'm',
  helpUri: null,
  isNew: false,
  ruleGroup: 'Injection',
  ...over,
});

describe('groupFindings', () => {
  it('groups by rule group, worst first, with counts and new findings', () => {
    const groups = groupFindings(
      [
        finding({ id: 1, ruleGroup: 'Cryptography', severity: 'Medium' }),
        finding({ id: 2, ruleGroup: 'Injection', severity: 'Low', isNew: true }),
        finding({ id: 3, ruleGroup: 'Injection', severity: 'Critical' }),
        finding({ id: 4, ruleGroup: null, severity: 'Critical' }),
      ],
      'ruleGroup',
    );

    expect(groups.map((g) => g.label)).toEqual(['Injection', 'Cryptography', 'Other']);
    expect(groups[0]).toEqual(expect.objectContaining({ worst: 'Critical', newCount: 1 }));
    expect(groups[0].findings.length).toBe(2);
  });

  it('groups by file and by severity', () => {
    const items = [
      finding({ id: 1, filePath: 'b.cs', severity: 'High' }),
      finding({ id: 2, filePath: 'a.cs', severity: 'Low' }),
      finding({ id: 3, filePath: 'a.cs', severity: 'Low' }),
    ];

    expect(groupFindings(items, 'file').map((g) => g.label)).toEqual(['b.cs', 'a.cs']);
    expect(groupFindings(items, 'severity').map((g) => g.label)).toEqual(['High', 'Low']);
  });
});

describe('effectiveGroupBy', () => {
  it('is flat for short lists and rule groups for long ones when left to the page', () => {
    expect(effectiveGroupBy('auto', 15)).toBe('none');
    expect(effectiveGroupBy('auto', 16)).toBe('ruleGroup');
    expect(effectiveGroupBy('none', 100)).toBe('none');
    expect(effectiveGroupBy('file', 2)).toBe('file');
  });
});
