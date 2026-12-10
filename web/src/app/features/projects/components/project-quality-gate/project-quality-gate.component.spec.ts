import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DEFAULT_QUALITY_GATE_POLICY } from '../../../../models/quality-gate.model';
import { ProjectDetail } from '../../models/project.model';
import { ProjectQualityGateComponent } from './project-quality-gate.component';

describe('ProjectQualityGateComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<ProjectQualityGateComponent>;
  let element: HTMLElement;

  const baseProject: ProjectDetail = {
    id: 'p1',
    name: 'alpha',
    repoUrl: null,
    mainBranch: 'main',
    createdAt: '2026-01-01T00:00:00Z',
    branches: [],
    disabledRules: [],
    ruleSettings: {},
    qualityGate: null,
    defaultQualityGate: DEFAULT_QUALITY_GATE_POLICY,
    effectiveQualityGate: DEFAULT_QUALITY_GATE_POLICY,
  };

  async function render(project: ProjectDetail = baseProject): Promise<void> {
    fixture = TestBed.createComponent(ProjectQualityGateComponent);
    fixture.componentRef.setInput('project', project);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  function button(text: string): HTMLButtonElement {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  }

  function radios(): HTMLInputElement[] {
    return [...element.querySelectorAll<HTMLInputElement>('input[type="radio"]')];
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ProjectQualityGateComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('shows inherited global conditions and saves a project override', async () => {
    await render();
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);

    expect(radios()[0].checked).toBe(true);
    expect(element.textContent).toContain('Inherited global conditions');
    expect(element.textContent).toContain('New critical or high issues ≤ 0');
    expect(button('Save quality gate').disabled).toBe(true);

    radios()[1].click();
    await fixture.whenStable();
    expect(element.querySelector('app-quality-gate-editor')).toBeTruthy();
    expect(button('Save quality gate').disabled).toBe(false);

    button('Add condition').click();
    await fixture.whenStable();
    button('Save quality gate').click();
    await settle();

    const patch = http.expectOne({ method: 'PATCH', url: '/api/admin/projects/p1' });
    expect(patch.request.body).toEqual({
      qualityGate: {
        conditions: [
          { scope: 'New', severity: 'High', match: 'AtOrAbove', maxIssues: 0 },
          {
            scope: 'New',
            severity: 'Critical',
            match: 'AtOrAbove',
            maxIssues: 0,
            category: 'Code',
          },
        ],
        coverage: null,
      },
    });
    patch.flush({ id: 'p1', qualityGate: patch.request.body.qualityGate });
    await settle();

    expect(saved).toHaveBeenCalled();
    expect(element.querySelector('[role="status"]')?.textContent).toContain(
      'Project quality gate saved',
    );
  });

  it('clears a project override back to the global default', async () => {
    await render({
      ...baseProject,
      qualityGate: {
        conditions: [{ scope: 'Open', severity: 'Critical', match: 'Exact', maxIssues: 0 }],
      },
    });

    expect(radios()[1].checked).toBe(true);
    expect(button('Save quality gate').disabled).toBe(true);

    radios()[0].click();
    await fixture.whenStable();
    expect(button('Save quality gate').disabled).toBe(false);

    button('Save quality gate').click();
    await settle();

    const patch = http.expectOne({ method: 'PATCH', url: '/api/admin/projects/p1' });
    expect(patch.request.body).toEqual({ clearQualityGate: true });
    patch.flush({ id: 'p1', qualityGate: null });
    await settle();

    expect(element.querySelector('[role="status"]')?.textContent).toContain('reset to global');
  });
});
