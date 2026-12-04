import { DismissalReasonPipe } from './dismissal-reason.pipe';

describe('DismissalReasonPipe', () => {
  it('names each reason', () => {
    const pipe = new DismissalReasonPipe();

    expect(pipe.transform('FalsePositive')).toBe('False positive');
    expect(pipe.transform('WontFix')).toBe('Won’t fix');
  });
});
