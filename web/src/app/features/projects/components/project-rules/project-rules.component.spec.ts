import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ruleDefinitions } from '../../../../testing/fixtures';
import { ProjectDetail } from '../../models/project.model';
import { ProjectRulesComponent } from './project-rules.component';

describe('ProjectRulesComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<ProjectRulesComponent>;
  let element: HTMLElement;

  const project: ProjectDetail = {
    id: 'p1',
    name: 'alpha',
    repoUrl: null,
    mainBranch: 'main',
    createdAt: '2026-01-01T00:00:00Z',
    branches: [],
    disabledRules: ['secret/jwt'],
  };

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [ProjectRulesComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ProjectRulesComponent);
    fixture.componentRef.setInput('project', project);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/rules').flush(ruleDefinitions());
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  function checkbox(id: string): HTMLInputElement {
    return element.querySelector<HTMLInputElement>(`input[data-rule="${id}"]`)!;
  }

  function button(text: string): HTMLButtonElement {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  }

  async function click(target: HTMLElement): Promise<void> {
    target.click();
    await fixture.whenStable();
  }

  it('checks the rules that run on the project', () => {
    expect(checkbox('csharp/sql-injection').checked).toBe(true);
    expect(checkbox('csharp/weak-hash').checked).toBe(true);
    expect(checkbox('secret/jwt').checked).toBe(false);
    expect(checkbox('sca/vulnerable-dependency').checked).toBe(true);
    expect(element.textContent).toContain('3 of 4 rules run on this project');
    expect(button('Save rules').disabled).toBe(true);
  });

  it('saves the rules turned off', async () => {
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);

    await click(checkbox('csharp/weak-hash'));
    await click(checkbox('secret/jwt'));
    await click(button('Save rules'));

    const request = http.expectOne('/api/admin/projects/p1');
    expect(request.request.method).toBe('PATCH');
    expect(request.request.body).toEqual({ disabledRules: ['csharp/weak-hash'] });
    request.flush({ ...project, disabledRules: ['csharp/weak-hash'] });
    await settle();

    expect(saved).toHaveBeenCalled();
    expect(element.querySelector('[role="status"]')?.textContent).toContain('Rules saved');
  });

  it('turns a whole group off and discards changes', async () => {
    const code = element.querySelector<HTMLElement>('[role="group"][aria-label="Code (C#)"]')!;
    await click(
      [...code.querySelectorAll('button')].find((b) => b.textContent?.includes('All off'))!,
    );

    expect(checkbox('csharp/sql-injection').checked).toBe(false);
    expect(checkbox('csharp/weak-hash').checked).toBe(false);
    expect(code.querySelector('h3')?.textContent).toContain('0 of 2 on');
    expect(button('Save rules').disabled).toBe(false);

    await click(button('Discard changes'));

    expect(checkbox('csharp/sql-injection').checked).toBe(true);
    expect(button('Save rules').disabled).toBe(true);
  });

  it('shows why saving failed', async () => {
    await click(checkbox('csharp/weak-hash'));
    await click(button('Save rules'));

    http
      .expectOne('/api/admin/projects/p1')
      .flush(
        { errors: { disabledRules: ['Unknown rules: csharp/weak-hash.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await settle();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Unknown rules');
  });
});
