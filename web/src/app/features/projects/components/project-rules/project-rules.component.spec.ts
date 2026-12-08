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
    ruleSettings: {},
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

  function complexityInput(): HTMLInputElement {
    return element.querySelector<HTMLInputElement>('input[data-param="csharp/complexity:max"]')!;
  }

  function calculationSelect(): HTMLSelectElement {
    return element.querySelector<HTMLSelectElement>(
      'select[data-param="csharp/complexity:calculation"]',
    )!;
  }

  async function typeComplexity(value: string): Promise<void> {
    const input = complexityInput();
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function selectCalculation(value: string): Promise<void> {
    const select = calculationSelect();
    select.value = value;
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();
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
    expect(element.textContent).toContain('4 of 5 rules run on this project');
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
    expect(request.request.body).toEqual({
      disabledRules: ['csharp/weak-hash'],
      ruleSettings: {},
    });
    request.flush({ ...project, disabledRules: ['csharp/weak-hash'] });
    await settle();

    expect(saved).toHaveBeenCalled();
    expect(element.querySelector('[role="status"]')?.textContent).toContain('Rules saved');
  });

  it('builds a field for each rule parameter and saves a new value', async () => {
    expect(calculationSelect().value).toBe('Cyclomatic');
    expect([...calculationSelect().options].map((o) => o.value)).toEqual([
      'Cyclomatic',
      'Cognitive',
    ]);
    expect(complexityInput().type).toBe('number');
    expect(complexityInput().min).toBe('1');
    expect(complexityInput().max).toBe('1000');
    expect(element.textContent).toContain('Maximum complexity');
    expect(complexityInput().value).toBe('15');

    await selectCalculation('Cognitive');
    await typeComplexity('25');
    expect(button('Save rules').disabled).toBe(false);
    await click(button('Save rules'));

    const request = http.expectOne('/api/admin/projects/p1');
    expect(request.request.body).toEqual({
      disabledRules: ['secret/jwt'],
      ruleSettings: { 'csharp/complexity': { calculation: 'Cognitive', max: 25 } },
    });
    request.flush({
      ...project,
      ruleSettings: { 'csharp/complexity': { calculation: 'Cognitive', max: 25 } },
    });
    await settle();

    expect(element.querySelector('[role="status"]')?.textContent).toContain('Rules saved');
  });

  it('does not save a value the parameter does not accept', async () => {
    for (const [value, message] of [
      ['0', 'from 1 to 1000'],
      ['1001', 'from 1 to 1000'],
      ['', 'whole number'],
      ['2.5', 'whole number'],
    ]) {
      await typeComplexity(value);

      expect(element.querySelector('.field-error')?.textContent).toContain(message);
      expect(button('Save rules').disabled).toBe(true);
    }

    await typeComplexity('1000');
    expect(element.querySelector('.field-error')).toBeNull();
    expect(button('Save rules').disabled).toBe(false);
  });

  it('resets parameters to their defaults, which are not stored', async () => {
    fixture.componentRef.setInput('project', {
      ...project,
      ruleSettings: { 'csharp/complexity': { calculation: 'Cognitive', max: 25 } },
    });
    await fixture.whenStable();
    expect(calculationSelect().value).toBe('Cognitive');
    expect(complexityInput().value).toBe('25');

    await click(
      element.querySelector<HTMLButtonElement>('[data-reset="csharp/complexity:calculation"]')!,
    );
    await click(element.querySelector<HTMLButtonElement>('[data-reset="csharp/complexity:max"]')!);
    expect(calculationSelect().value).toBe('Cyclomatic');
    expect(complexityInput().value).toBe('15');
    await click(button('Save rules'));

    const request = http.expectOne('/api/admin/projects/p1');
    expect(request.request.body).toEqual({ disabledRules: ['secret/jwt'], ruleSettings: {} });
    request.flush(project);
    await settle();
  });

  it('keeps settings of rules no loaded plugin lists', async () => {
    fixture.componentRef.setInput('project', {
      ...project,
      ruleSettings: { 'gone/rule': { level: 2 } },
    });
    await fixture.whenStable();

    await click(checkbox('csharp/weak-hash'));
    await click(button('Save rules'));

    const request = http.expectOne('/api/admin/projects/p1');
    expect(request.request.body.ruleSettings).toEqual({ 'gone/rule': { level: 2 } });
    request.flush(project);
    await settle();
  });

  it('discards an edited maximum', async () => {
    await typeComplexity('30');
    await click(button('Discard changes'));

    expect(complexityInput().value).toBe('15');
    expect(button('Save rules').disabled).toBe(true);
  });

  it('turns a whole group off and discards changes', async () => {
    const code = element.querySelector<HTMLElement>('[role="group"][aria-label="C# rules"]')!;
    await click(
      [...code.querySelectorAll('button')].find((b) => b.textContent?.includes('All off'))!,
    );

    expect(checkbox('csharp/sql-injection').checked).toBe(false);
    expect(checkbox('csharp/weak-hash').checked).toBe(false);
    expect(code.querySelector('h3')?.textContent).toContain('0 of 3 on');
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
