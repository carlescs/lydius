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
    // The fixture's cognitive complexity rule is off by default: the project turned it on.
    ruleStates: { 'secret/jwt': 'Disabled', 'csharp/cognitive-complexity': 'Enabled' },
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

  function stateSelect(id: string): HTMLSelectElement {
    return element.querySelector<HTMLSelectElement>(`select[data-rule="${id}"]`)!;
  }

  /** Whether a rule runs, as its drop-down shows: its own state, or the one it inherits. */
  function runs(id: string): boolean {
    const select = stateSelect(id);
    return select.value === ''
      ? select.selectedOptions[0].textContent!.includes('Enabled')
      : select.value === 'Enabled';
  }

  /** Picks a state for a rule: `''` inherits. */
  async function pickState(id: string, value: '' | 'Enabled' | 'Disabled'): Promise<void> {
    const select = stateSelect(id);
    select.value = value;
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();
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

  it('shows the state of each rule and what it inherits', () => {
    expect(runs('csharp/sql-injection')).toBe(true);
    expect(stateSelect('csharp/sql-injection').value).toBe('');
    expect(stateSelect('csharp/sql-injection').selectedOptions[0].textContent?.trim()).toBe(
      'Inherit (Enabled)',
    );
    expect(stateSelect('secret/jwt').value).toBe('Disabled');
    expect(runs('secret/jwt')).toBe(false);
    expect(stateSelect('csharp/cognitive-complexity').value).toBe('Enabled');
    expect(runs('sca/vulnerable-dependency')).toBe(true);
    expect(element.textContent).toContain('5 of 6 rules run on this project');
    expect(button('Save rules').disabled).toBe(true);
  });

  it('inherits the server-wide state of a rule', async () => {
    fixture.componentRef.setInput('project', {
      ...project,
      ruleStates: {},
      defaultRuleStates: { 'csharp/weak-hash': 'Disabled' },
    });
    await fixture.whenStable();

    expect(stateSelect('csharp/weak-hash').selectedOptions[0].textContent?.trim()).toBe(
      'Inherit (Disabled)',
    );
    expect(stateSelect('csharp/cognitive-complexity').selectedOptions[0].textContent?.trim()).toBe(
      'Inherit (Disabled)',
    );
    expect(runs('secret/jwt')).toBe(true);
    expect(element.textContent).toContain('4 of 6 rules run on this project');
  });

  it('saves the states the project chooses', async () => {
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);

    await pickState('csharp/weak-hash', 'Disabled');
    await pickState('secret/jwt', '');
    await click(button('Save rules'));

    const request = http.expectOne('/api/admin/projects/p1');
    expect(request.request.method).toBe('PATCH');
    expect(request.request.body).toEqual({
      ruleStates: { 'csharp/cognitive-complexity': 'Enabled', 'csharp/weak-hash': 'Disabled' },
      ruleSettings: {},
      severityOverrides: {},
    });
    request.flush({ ...project, ruleStates: { 'csharp/weak-hash': 'Disabled' } });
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
      ruleStates: { 'secret/jwt': 'Disabled', 'csharp/cognitive-complexity': 'Enabled' },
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
      ruleStates: { 'secret/jwt': 'Disabled', 'csharp/cognitive-complexity': 'Enabled' },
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

    await pickState('csharp/weak-hash', 'Disabled');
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

  it('turns a whole group off, lets it inherit and discards changes', async () => {
    const code = element.querySelector<HTMLElement>('[role="group"][aria-label="C# rules"]')!;
    const groupButton = (text: string) =>
      [...code.querySelectorAll('button')].find((b) => b.textContent?.trim() === text)!;
    await click(groupButton('All off'));

    expect(stateSelect('csharp/sql-injection').value).toBe('Disabled');
    expect(runs('csharp/weak-hash')).toBe(false);
    expect(code.querySelector('h2')?.textContent).toContain('0 of 4 on');
    expect(button('Save rules').disabled).toBe(false);

    await click(groupButton('All inherit'));

    expect(stateSelect('csharp/cognitive-complexity').value).toBe('');
    expect(runs('csharp/cognitive-complexity')).toBe(false); // off by default
    expect(code.querySelector('h2')?.textContent).toContain('3 of 4 on');

    await click(button('Discard changes'));

    expect(runs('csharp/sql-injection')).toBe(true);
    expect(stateSelect('csharp/cognitive-complexity').value).toBe('Enabled');
    expect(button('Save rules').disabled).toBe(true);
  });

  it("lists a plugin's rules by group and turns one group off", async () => {
    const code = element.querySelector<HTMLElement>('[role="group"][aria-label="C# rules"]')!;
    const headings = [...code.querySelectorAll('h3')].map((h) =>
      h.textContent?.replace(/\s+/g, ' ').trim(),
    );
    expect(headings).toEqual([
      'Cryptography (1 of 1 on)',
      'Injection (1 of 1 on)',
      'Maintainability (2 of 2 on)',
    ]);
    const secrets = element.querySelector<HTMLElement>('[role="group"][aria-label="Secrets"]')!;
    expect(secrets.querySelector('h3')).toBeNull();

    const maintainability = code.querySelector<HTMLElement>('[data-section="Maintainability"]')!;
    await click(
      [...maintainability.querySelectorAll('button')].find((b) =>
        b.textContent?.includes('All off'),
      )!,
    );

    expect(runs('csharp/cyclomatic-complexity')).toBe(false);
    expect(runs('csharp/cognitive-complexity')).toBe(false);
    expect(runs('csharp/sql-injection')).toBe(true);
    expect(maintainability.querySelector('h3')?.textContent).toContain('0 of 2 on');
    expect(code.querySelector('h2')?.textContent).toContain('2 of 4 on');
  });

  it('sets only the rules the filters show when a whole plugin is changed', async () => {
    fixture.componentRef.setInput('filter', { plugin: 'lydius.csharp', q: 'complexity' });
    await fixture.whenStable();
    expect(element.querySelectorAll('select[data-rule]')).toHaveLength(2);
    expect(element.textContent).toContain('2 of 6 rules');

    await click(button('All shown off'));
    expect(element.querySelector('app-save-bar')?.textContent).toContain('2 rules changed');
    fixture.componentRef.setInput('filter', {});
    await fixture.whenStable();

    expect(runs('csharp/cyclomatic-complexity')).toBe(false);
    expect(runs('csharp/sql-injection')).toBe(true);
  });

  it('names the rule with an invalid setting by the save button, also when filtered out', async () => {
    await typeComplexity('');
    fixture.componentRef.setInput('filter', { plugin: 'lydius.secrets' });
    await fixture.whenStable();

    expect(element.querySelector('app-save-bar')?.textContent).toContain('Check the settings of');
    expect(button('Save rules').disabled).toBe(true);
  });

  it('shows why saving failed', async () => {
    await pickState('csharp/weak-hash', 'Disabled');
    await click(button('Save rules'));

    http
      .expectOne('/api/admin/projects/p1')
      .flush(
        { errors: { 'ruleStates.csharp/weak-hash': ['Unknown rule.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await settle();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Unknown rule');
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
