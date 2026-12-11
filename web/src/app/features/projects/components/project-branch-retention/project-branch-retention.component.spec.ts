import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { toastMessages } from '../../../../testing/toasts';
import { ProjectDetail } from '../../models/project.model';
import { ProjectBranchRetentionComponent } from './project-branch-retention.component';

describe('ProjectBranchRetentionComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<ProjectBranchRetentionComponent>;
  let element: HTMLElement;

  const project: ProjectDetail = {
    id: 'p1',
    name: 'alpha',
    repoUrl: null,
    mainBranch: 'master',
    createdAt: '2026-01-01T00:00:00Z',
    branches: [],
    disabledRules: [],
    ruleSettings: {},
    branchRetentionRules: null,
    defaultBranchRetentionRules: [
      { pattern: 'claude/*', days: 7 },
      { pattern: 'release/*', days: 0 },
    ],
  };

  async function render(detail: ProjectDetail): Promise<void> {
    fixture = TestBed.createComponent(ProjectBranchRetentionComponent);
    fixture.componentRef.setInput('project', detail);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  const button = (text: string) =>
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  const radios = () => element.querySelectorAll<HTMLInputElement>('input[type="radio"]');

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ProjectBranchRetentionComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('shows the inherited server rules', async () => {
    await render(project);
    expect(radios()[0].checked).toBe(true);
    expect(element.textContent).toContain('claude/* — removed after 7 days without an analysis');
    expect(element.textContent).toContain('release/* — kept');
    expect(button('Save branch cleanup').disabled).toBe(true);
  });

  it('overrides the server rules, starting from them', async () => {
    await render(project);
    radios()[1].click();
    await fixture.whenStable();

    const days = element.querySelectorAll<HTMLInputElement>(
      'input[aria-label="Days without an analysis"]',
    );
    expect(days.length).toBe(2);
    days[0].value = '3';
    days[0].dispatchEvent(new Event('input'));
    await fixture.whenStable();

    button('Save branch cleanup').click();
    await settle();
    const save = http.expectOne({ method: 'PATCH', url: '/api/admin/projects/p1' });
    expect(save.request.body).toEqual({
      branchRetentionRules: [
        { pattern: 'claude/*', days: 3 },
        { pattern: 'release/*', days: 0 },
      ],
    });
    save.flush({});
    await settle();
    expect(toastMessages()).toContain('Branch cleanup rules saved');
  });

  it('goes back to the server rules', async () => {
    await render({ ...project, branchRetentionRules: [] });
    expect(radios()[1].checked).toBe(true);
    expect(element.textContent).toContain('No rules: branches are never removed.');

    radios()[0].click();
    await fixture.whenStable();
    button('Save branch cleanup').click();
    await settle();
    const save = http.expectOne({ method: 'PATCH', url: '/api/admin/projects/p1' });
    expect(save.request.body).toEqual({ clearBranchRetentionRules: true });
    save.flush({});
    await settle();
  });
});
