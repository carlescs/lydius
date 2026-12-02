import { ShortShaPipe } from './short-sha.pipe';

describe('ShortShaPipe', () => {
  const pipe = new ShortShaPipe();

  it('keeps the first seven characters', () => {
    expect(pipe.transform('0123456789abcdef')).toBe('0123456');
  });

  it('leaves short values and handles missing ones', () => {
    expect(pipe.transform('abc')).toBe('abc');
    expect(pipe.transform(null)).toBe('');
  });
});
