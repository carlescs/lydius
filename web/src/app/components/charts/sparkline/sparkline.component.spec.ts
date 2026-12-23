import { TestBed } from '@angular/core/testing';
import { SparklineComponent } from './sparkline.component';

describe('SparklineComponent', () => {
  async function render(values: readonly number[], label = 'Issue trend'): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(SparklineComponent);
    fixture.componentRef.setInput('values', values);
    fixture.componentRef.setInput('label', label);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('draws a line, wash area and endpoint dot for multiple points', async () => {
    const element = await render([5, 3, 4, 1], 'Open issues over last 4 analyses');

    const svg = element.querySelector('svg[role="img"]');
    expect(svg?.getAttribute('aria-label')).toBe('Open issues over last 4 analyses');
    expect(element.querySelectorAll('path')).toHaveLength(2);
    expect(element.querySelector('circle')).toBeTruthy();
  });

  it('draws a flat centered line when all values are equal', async () => {
    const element = await render([2, 2, 2]);

    const line = element.querySelectorAll('path')[1];
    expect(line.getAttribute('d')).toBe('M4,12L44,12L84,12');
    expect(element.querySelector('circle')?.getAttribute('cy')).toBe('12');
  });

  it('draws only the endpoint dot for a single value', async () => {
    const element = await render([4]);

    expect(element.querySelectorAll('path')).toHaveLength(0);
    expect(element.querySelector('circle')).toBeTruthy();
  });
});
