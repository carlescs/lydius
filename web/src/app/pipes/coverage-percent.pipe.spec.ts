import { CoveragePercentPipe } from './coverage-percent.pipe';

describe('CoveragePercentPipe', () => {
  const pipe = new CoveragePercentPipe();

  it('shows one decimal at most', () => {
    expect(pipe.transform(81.24)).toBe('81.2%');
    expect(pipe.transform(50)).toBe('50%');
    expect(pipe.transform(0)).toBe('0%');
  });

  it('shows a dash when there was nothing to cover', () => {
    expect(pipe.transform(null)).toBe('–');
    expect(pipe.transform(undefined)).toBe('–');
  });
});
