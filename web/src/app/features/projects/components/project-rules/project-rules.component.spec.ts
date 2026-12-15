import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ruleDefinitions } from '../../../../testing/fixtures';
import { ProjectDetail } from '../../models/project.model';
import { ProjectRulesComponent } from './project-rules.component';
import { toastMessages } from '../../../../testing/toasts';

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

  function complexityInput(rule = 'csharp/cyclomatic-complexity'): HTMLInputElement {
    return element.querySelector<HTMLInputElement>(`input[data-param="${rule}:max"]`)!;
  }

  function cognitiveInput(): HTMLInputElement {
    return complexityInput('csharp/cognitive-complexity');
  }

  async function typeComplexity(value: string, input = complexityInput()): Promise<void> {
    input.value = value;
    input.dispatchEvent(new Event('input'));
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
    expect(element.textContent).toContain('5 of 6 rules run on this project');
    expect(button('Save rules').disabled).toBe(true);
  });

  it('marks the rules that are off by default', () => {
    const marked = [...element.querySelectorAll('label')]
      .filter((label) => label.textContent?.includes('Off by default'))
      .map((label) => label.querySelector('input')?.dataset['rule']);
    expect(marked).toEqual(['csharp/cognitive-complexity']);
    // The project turned it on: the server leaves it out of disabledRules.
    expect(checkbox('csharp/cognitive-complexity').checked).toBe(true);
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
      severityOverrides: {},
    });
    request.flush({ ...project, disabledRules: ['csharp/weak-hash'] });
    await settle();

    expect(saved).toHaveBeenCalled();
    expect(toastMessages()).toContain('Rules saved');
  });

  it('builds a field for each rule parameter and saves a new value', async () => {
    expect(complexityInput().type).toBe('number');
    expect(complexityInput().min).toBe('1');
    expect(complexityInput().max).toBe('1000');
    expect(element.textContent).toContain('Maximum cyclomatic complexity');
    expect(element.textContent).toContain('Maximum cognitive complexity');
    expect(complexityInput().value).toBe('15');
    expect(cognitiveInput().value).toBe('15');

    await typeComplexity('25');
    await typeComplexity('30', cognitiveInput());
    expect(button('Save rules').disabled).toBe(false);
    await click(button('Save rules'));

    const request = http.expectOne('/api/admin/projects/p1');
    expect(request.request.body).toEqual({
      disabledRules: ['secret/jwt'],
      ruleSettings: {
        'csharp/cyclomatic-complexity': { max: 25 },
        'csharp/cognitive-complexity': { max: 30 },
      },
      severityOverrides: {},
    });
    request.flush({
      ...project,
      ruleSettings: {
        'csharp/cyclomatic-complexity': { max: 25 },
        'csharp/cognitive-complexity': { max: 30 },
      },
    });
    await settle();

    expect(toastMessages()).toContain('Rules saved');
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
      ruleSettings: {
        'csharp/cyclomatic-complexity': { max: 25 },
        'csharp/cognitive-complexity': { max: 30 },
      },
    });
    await fixture.whenStable();
    expect(complexityInput().value).toBe('25');
    expect(cognitiveInput().value).toBe('30');

    for (const rule of ['csharp/cyclomatic-complexity', 'csharp/cognitive-complexity']) {
      await click(element.querySelector<HTMLButtonElement>(`[data-reset="${rule}:max"]`)!);
    }
    expect(complexityInput().value).toBe('15');
    expect(cognitiveInput().value).toBe('15');
    await click(button('Save rules'));

    const request = http.expectOne('/api/admin/projects/p1');
    expect(request.request.body).toEqual({
      disabledRules: ['secret/jwt'],
      ruleSettings: {},
      severityOverrides: {},
    });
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
    expect(code.querySelector('h3')?.textContent).toContain('0 of 4 on');
    expect(button('Save rules').disabled).toBe(false);

    await click(button('Discard changes'));

    expect(checkbox('csharp/sql-injection').checked).toBe(true);
    expect(button('Save rules').disabled).toBe(true);
  });

  it("lists a plugin's rules by group and turns one group off", async () => {
    const code = element.querySelector<HTMLElement>('[role="group"][aria-label="C# rules"]')!;
    const headings = [...code.querySelectorAll('h4')].map((h) =>
      h.textContent?.replace(/\s+/g, ' ').trim(),
    );
    expect(headings).toEqual([
      'Cryptography (1 of 1 on)',
      'Injection (1 of 1 on)',
      'Maintainability (2 of 2 on)',
    ]);
    const secrets = element.querySelector<HTMLElement>('[role="group"][aria-label="Secrets"]')!;
    expect(secrets.querySelector('h4')).toBeNull();

    const maintainability = code.querySelector<HTMLElement>('[data-section="Maintainability"]')!;
    await click(
      [...maintainability.querySelectorAll('button')].find((b) =>
        b.textContent?.includes('All off'),
      )!,
    );

    expect(checkbox('csharp/cyclomatic-complexity').checked).toBe(false);
    expect(checkbox('csharp/cognitive-complexity').checked).toBe(false);
    expect(checkbox('csharp/sql-injection').checked).toBe(true);
    expect(maintainability.querySelector('h4')?.textContent).toContain('0 of 2 on');
    expect(code.querySelector('h3')?.textContent).toContain('2 of 4 on');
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

  function severitySelect(rule: string): HTMLButtonElement {
    return element.querySelector<HTMLButtonElement>(`button[data-severity="${rule}"]`)!;
  }

  /** Opens a rule's severity list and picks `value` ('' for the fallback). */
  async function choose(trigger: HTMLButtonElement, value: string): Promise<void> {
    trigger.click();
    await fixture.whenStable();
    document.querySelector<HTMLElement>(`[role="option"][data-option="${value}"]`)!.click();
    await fixture.whenStable();
  }

  it('shows the severity each rule inherits', async () => {
    fixture.componentRef.setInput('project', {
      ...project,
      defaultSeverityOverrides: { 'csharp/weak-hash': 'High' },
    });
    await fixture.whenStable();

    expect(severitySelect('csharp/weak-hash').textContent?.replace(/\s+/g, '')).toBe('HighInherit');
    expect(severitySelect('csharp/sql-injection').textContent?.replace(/\s+/g, '')).toBe(
      'HighInherit',
    );
    expect(severitySelect('sca/vulnerable-dependency')).toBeNull();
    expect(element.textContent).toContain('Per advisory');
  });

  it('saves the severities the project chooses', async () => {
    await choose(severitySelect('csharp/weak-hash'), 'Info');
    // Choosing the inherited severity pins it against later server-wide changes.
    await choose(severitySelect('csharp/sql-injection'), 'High');
    await click(button('Save rules'));

    const request = http.expectOne('/api/admin/projects/p1');
    expect(request.request.body.severityOverrides).toEqual({
      'csharp/weak-hash': 'Info',
      'csharp/sql-injection': 'High',
    });
    request.flush(project);
    await settle();
  });

  it('rolls severities back to the inherited ones', async () => {
    fixture.componentRef.setInput('project', {
      ...project,
      severityOverrides: { 'csharp/weak-hash': 'Low', 'csharp/sql-injection': 'Critical' },
    });
    await fixture.whenStable();
    expect(severitySelect('csharp/weak-hash').dataset['value']).toBe('Low');

    await choose(severitySelect('csharp/sql-injection'), '');
    expect(button('Save rules').disabled).toBe(false);
    await click(button('Inherit all severities'));
    expect(severitySelect('csharp/weak-hash').dataset['value']).toBe('');
    await click(button('Save rules'));

    const request = http.expectOne('/api/admin/projects/p1');
    expect(request.request.body.severityOverrides).toEqual({});
    request.flush(project);
    await settle();
  });
});
