import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ProjectDetail } from '../../models/project.model';
import {
  exclusionsError,
  parseExclusions,
  ProjectExclusionsComponent,
} from './project-exclusions.component';
import { toastMessages } from '../../../../testing/toasts';

describe('ProjectExclusionsComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<ProjectExclusionsComponent>;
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
    analysisExclusions: ['samples/'],
    coverageExclusions: [],
  };

  async function render(project: ProjectDetail = baseProject): Promise<void> {
    fixture = TestBed.createComponent(ProjectExclusionsComponent);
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

  function textarea(id: string): HTMLTextAreaElement {
    return element.querySelector<HTMLTextAreaElement>(`#${id}`)!;
  }

  async function type(id: string, value: string): Promise<void> {
    const area = textarea(id);
    area.value = value;
    area.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ProjectExclusionsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('shows the saved patterns one per line and saves both lists', async () => {
    await render();
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);

    expect(textarea('analysis-exclusions').value).toBe('samples/');
    expect(textarea('coverage-exclusions').value).toBe('');
    expect(button('Save exclusions').disabled).toBe(true);

    await type('analysis-exclusions', 'samples/\n\n  *.Designer.cs  \nsamples/');
    await type('coverage-exclusions', '**/Migrations/**');
    expect(button('Save exclusions').disabled).toBe(false);

    button('Save exclusions').click();
    await settle();

    const patch = http.expectOne({ method: 'PATCH', url: '/api/admin/projects/p1' });
    expect(patch.request.body).toEqual({
      analysisExclusions: ['samples/', '*.Designer.cs'],
      coverageExclusions: ['**/Migrations/**'],
    });
    patch.flush({ id: 'p1' });
    await settle();

    expect(saved).toHaveBeenCalled();
    expect(toastMessages()).toContain('Exclusions saved');
  });

  it('refuses patterns outside the repository and discards changes', async () => {
    await render();

    await type('coverage-exclusions', '../other/**');
    expect(element.textContent).toContain('points outside the repository');
    expect(button('Save exclusions').disabled).toBe(true);
    expect(textarea('coverage-exclusions').getAttribute('aria-invalid')).toBe('true');

    button('Discard changes').click();
    await fixture.whenStable();
    expect(textarea('coverage-exclusions').value).toBe('');
    expect(button('Discard changes').disabled).toBe(true);
  });

  it('parses and checks patterns', () => {
    expect(parseExclusions('a/**\r\n# note\n\n b \na/**')).toEqual(['a/**', 'b']);
    expect(exclusionsError(['src\\..\\x'])).toContain('outside');
    expect(exclusionsError(Array.from({ length: 201 }, (_, i) => `d${i}/`))).toContain('At most');
    expect(exclusionsError(['src/**'])).toBeNull();
  });
});
