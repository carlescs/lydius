import { TestBed } from '@angular/core/testing';
import { WhenPipe } from './when.pipe';

describe('WhenPipe', () => {
  const now = new Date(2026, 11, 10, 18, 0);
  const pipe = () => TestBed.runInInjectionContext(() => new WhenPipe());

  it('says today and yesterday, then the date, with the year only for past years', () => {
    expect(pipe().transform(new Date(2026, 11, 10, 15, 29), now)).toBe('Today, 15:29');
    expect(pipe().transform(new Date(2026, 11, 9, 23, 5), now)).toBe('Yesterday, 23:05');
    expect(pipe().transform(new Date(2026, 11, 8, 9, 0), now)).toBe('Dec 8, 09:00');
    expect(pipe().transform(new Date(2025, 11, 8, 9, 0), now)).toBe('Dec 8, 2025, 09:00');
  });

  it('shows nothing without a value', () => {
    expect(pipe().transform(null)).toBe('');
  });
});
