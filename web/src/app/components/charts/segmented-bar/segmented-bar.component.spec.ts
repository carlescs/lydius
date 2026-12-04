import { ComponentFixture, TestBed } from '@angular/core/testing';
import { severityParts } from '../../../models/chart.model';
import { SegmentedBarComponent } from './segmented-bar.component';

describe('SegmentedBarComponent', () => {
  let fixture: ComponentFixture<SegmentedBarComponent>;
  let element: HTMLElement;

  async function render(inputs: Record<string, unknown>): Promise<void> {
    fixture = TestBed.createComponent(SegmentedBarComponent);
    fixture.componentRef.setInput('label', 'Findings by severity');
    for (const [name, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(name, value);
    }
    await fixture.whenStable();
    element = fixture.nativeElement as HTMLElement;
  }

  const parts = severityParts([
    { severity: 'Critical', count: 1 },
    { severity: 'Low', count: 300 },
  ]);

  it('draws only the parts with a value and names them with count and share', async () => {
    await render({ parts });

    const labels = [...element.querySelectorAll('[role=img]')].map((p) =>
      p.getAttribute('aria-label'),
    );
    expect(labels).toEqual(['Critical: 1 (0%)', 'Low: 300 (100%)']);
  });

  it('prints counts that fit inside their part and gives the others to the legend', async () => {
    await render({ parts });

    const blocks = [...element.querySelectorAll('[role=img]')].map((p) => p.textContent?.trim());
    expect(blocks).toEqual(['', '300']);
    const legend = [...element.querySelectorAll('li')].map((li) =>
      li.textContent?.replace(/\s+/g, ' ').trim(),
    );
    expect(legend).toEqual(['Critical 1', 'Low']);
  });

  it('emits the key of a selected part', async () => {
    await render({ parts, selectable: true });
    const selected: string[] = [];
    fixture.componentInstance.partSelect.subscribe((key) => selected.push(key));

    element.querySelector<HTMLButtonElement>('button[aria-label^="Low"]')!.click();

    expect(selected).toEqual(['Low']);
  });

  it('has a compact thin variant described in its accessible name', async () => {
    await render({ parts, variant: 'thin' });

    expect(element.querySelector('[role=img]')?.getAttribute('aria-label')).toBe(
      'Findings by severity: Critical: 1 (0%), Low: 300 (100%)',
    );
    expect(element.querySelector('ul')).toBeNull();
  });

  it('says so when there is nothing to split', async () => {
    await render({ parts: severityParts([]), variant: 'thin' });

    expect(element.querySelector('[role=img]')?.getAttribute('aria-label')).toBe(
      'Findings by severity: none',
    );
  });
});
