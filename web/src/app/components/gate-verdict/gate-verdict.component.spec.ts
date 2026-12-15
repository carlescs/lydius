import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AnalysisSummary } from '../../models/analysis.model';
import { analysisSummary } from '../../testing/fixtures';
import { GateVerdictComponent } from './gate-verdict.component';

describe('GateVerdictComponent', () => {
  function render(analysis: AnalysisSummary): HTMLElement {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(GateVerdictComponent);
    fixture.componentRef.setInput('analysis', analysis);
    fixture.componentRef.setInput('analysisLink', ['/projects', 'p1', 'analyses', 'a1']);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('says the gate passed, with nothing to show', () => {
    const element = render(analysisSummary({ gate: 'Passed', gateReason: 'No new issues.' }));

    expect(element.textContent).toContain('Gate passed');
    expect(element.textContent).toContain('No new issues.');
    expect(element.querySelector('[data-testid="blocking-link"]')).toBeNull();
  });

  it('links a failed gate to its blocking issues, counted when one condition failed', () => {
    const failure = { scope: 'New', severities: ['High'], category: 'All', maxIssues: 0 } as const;
    const one = render(
      analysisSummary({ gate: 'Failed', gateFailures: [{ ...failure, count: 1 }] }),
    );
    const link = one.querySelector('[data-testid="blocking-link"]')!;
    expect(link.textContent).toContain('Show the blocking issue');
    expect(link.getAttribute('href')).toBe('/projects/p1/analyses/a1?blocking=true');

    TestBed.resetTestingModule();
    const several = render(
      analysisSummary({
        gate: 'Failed',
        gateFailures: [
          { ...failure, count: 3 },
          { ...failure, scope: 'Open', count: 5 },
        ],
      }),
    );
    expect(several.querySelector('[data-testid="blocking-link"]')?.textContent).toContain(
      'Show the blocking issues',
    );
  });

  it('shows no link for a failed gate the server kept no conditions of', () => {
    const element = render(analysisSummary({ gate: 'Failed', gateFailures: null }));
    expect(element.textContent).toContain('Gate failed');
    expect(element.querySelector('[data-testid="blocking-link"]')).toBeNull();
  });
});
