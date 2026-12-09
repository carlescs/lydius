// Fixture for coverage tests: line numbers matter, see the README.
export const add = (a: number, b: number): number => a + b;

export function clamp(value: number, max: number): number {
  if (value > max) {
    return max;
  }
  return value;
}
