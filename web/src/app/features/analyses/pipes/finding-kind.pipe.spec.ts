import { FindingKindPipe } from './finding-kind.pipe';

describe('FindingKindPipe', () => {
  it('names each kind in words', () => {
    const pipe = new FindingKindPipe();

    expect(pipe.transform('Sast')).toBe('Code issue');
    expect(pipe.transform('Secret')).toBe('Secret');
    expect(pipe.transform('Sca')).toBe('Dependency advisory');
  });
});
