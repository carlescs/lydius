import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ruleDefinitions } from '../../../../testing/fixtures';
import { ServerSettings } from '../../../settings/models/server-settings.model';
import { PluginList } from '../../models/plugin.model';
import { NO_RULE_FILTER } from '../../models/rule-filter';
import { RulesPageComponent } from './rules-page.component';
import { toastMessages } from '../../../../testing/toasts';

describe('RulesPageComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<RulesPageComponent>;

  const plugins: PluginList = {
    pluginsPath: '/app/plugins',
    plugins: [
      {
        id: 'lydius.csharp',
        name: 'C# rules',
        description: 'Roslyn checks.',
        version: '1.4.0',
        path: '/app/plugins/Lydius.Rules.CSharp/Lydius.Rules.CSharp.dll',
        ruleCount: 3,
      },
      {
        id: 'lydius.secrets',
        name: 'Secrets',
        description: 'Hard-coded credentials.',
        version: '1.4.0',
        path: '/app/plugins/Lydius.Rules.Secrets/Lydius.Rules.Secrets.dll',
        ruleCount: 1,
      },
    ],
    problems: [{ path: '/app/plugins/old/Old.dll', message: 'Written for plugin API 2.' }],
  };

  function serverSettings(overrides: Partial<ServerSettings> = {}): ServerSettings {
    return {
      mcpEnabled: false,
      passkeysEnabled: true,
      activeBranchWindowDays: 30,
      analysisRetentionDays: 0,
      qualityGate: { conditions: [] },
      severityOverrides: {},
      branchRetentionRules: [],
      ruleStates: {},
      ...overrides,
    };
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [RulesPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    // Both cards start collapsed; most tests look inside them.
    localStorage.setItem('lydius.rules.pluginsCollapsed', 'false');
    localStorage.setItem('lydius.rules.defaultsCollapsed', 'false');
  });

  afterEach(() => {
    localStorage.removeItem('lydius.rules.pluginsCollapsed');
    localStorage.removeItem('lydius.rules.defaultsCollapsed');
    http.verify();
  });

  async function render(
    response: object | null,
    status = 200,
    settings: ServerSettings = serverSettings(),
    inputs: Record<string, unknown> = {},
  ): Promise<HTMLElement> {
    fixture = TestBed.createComponent(RulesPageComponent);
    for (const [name, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(name, value);
    }
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne('/api/rules')
      .flush(response, { status, statusText: status === 200 ? 'OK' : 'Server Error' });
    http.expectOne('/api/admin/plugins').flush(plugins);
    http.expectOne('/api/admin/settings').flush(settings);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  function severitySelect(element: HTMLElement, rule: string): HTMLButtonElement {
    return element.querySelector<HTMLButtonElement>(`button[data-severity="${rule}"]`)!;
  }

  /** Opens a rule's severity list and picks `value` ('' for the fallback). */
  async function choose(trigger: HTMLButtonElement, value: string): Promise<void> {
    trigger.click();
    await fixture.whenStable();
    document.querySelector<HTMLElement>(`[role="option"][data-option="${value}"]`)!.click();
    await fixture.whenStable();
  }

  function button(element: HTMLElement, text: string): HTMLButtonElement {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  }

  it('lists the rules by plugin, then dependencies', async () => {
    const element = await render(ruleDefinitions());

    const headings = [...element.querySelectorAll('h2')].map((h) => h.textContent?.trim());
    expect(headings).toEqual([
      'Plugins',
      'Defaults for every project',
      'C# rules (4)',
      'Secrets (1)',
      'Dependencies (1)',
    ]);
    const sections = [...element.querySelectorAll('tbody th[scope="colgroup"]')].map((th) =>
      th.textContent?.replace(/\s+/g, ' ').trim(),
    );
    expect(sections).toEqual([
      'Cryptography (1)1 on',
      'Injection (1)1 on',
      'Maintainability (2)1 on',
    ]);
    const rows = [...element.querySelectorAll('tbody tr')].filter((row) => row.querySelector('td'));
    expect(rows.map((row) => row.querySelector('code')?.textContent)).toEqual([
      'csharp/weak-hash',
      'csharp/sql-injection',
      'csharp/cyclomatic-complexity',
      'csharp/cognitive-complexity',
      'secret/jwt',
      'sca/vulnerable-dependency',
    ]);
    expect(rows[1].querySelector('a')?.getAttribute('href')).toBe(
      'https://cwe.mitre.org/data/definitions/89.html',
    );
    const severity = severitySelect(element, 'csharp/sql-injection');
    expect(severity.dataset['value']).toBe('');
    expect(severity.textContent).toContain('High');
    expect(severity.textContent).toContain('Default');
    const parameters = [...rows[2].querySelectorAll('[data-test="parameter"]')].map((el) =>
      el.textContent?.trim(),
    );
    expect(parameters).toEqual(['Setting · Maximum cyclomatic complexity: 15 (1 to 1000)']);
    expect(rows[5].textContent).toContain('Per advisory');
  });

  it('turns rules on or off for every project', async () => {
    const element = await render(ruleDefinitions());
    const state = (id: string) =>
      element.querySelector<HTMLSelectElement>(`select[data-state="${id}"]`)!;
    expect(state('csharp/weak-hash').value).toBe('Enabled');
    expect(state('csharp/weak-hash').selectedOptions[0].textContent?.trim()).toBe(
      'Enabled (default)',
    );
    // The fixture's cognitive complexity rule is off by default.
    expect(state('csharp/cognitive-complexity').value).toBe('Disabled');
    expect(state('csharp/cognitive-complexity').selectedOptions[0].textContent?.trim()).toBe(
      'Disabled (default)',
    );

    for (const [id, value] of [
      ['csharp/weak-hash', 'Disabled'],
      ['csharp/cognitive-complexity', 'Enabled'],
      // Choosing a rule's own default is no choice.
      ['csharp/sql-injection', 'Enabled'],
    ]) {
      state(id).value = value;
      state(id).dispatchEvent(new Event('change'));
    }
    await fixture.whenStable();
    expect(element.textContent).toContain('2 rule(s) turned on or off for every project');
    await click(button(element, 'Save rules'));

    const request = http.expectOne('/api/admin/settings');
    expect(request.request.body).toEqual({
      ruleStates: { 'csharp/weak-hash': 'Disabled', 'csharp/cognitive-complexity': 'Enabled' },
      severityOverrides: {},
    });
    request.flush(
      serverSettings({
        ruleStates: { 'csharp/weak-hash': 'Disabled', 'csharp/cognitive-complexity': 'Enabled' },
      }),
    );
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();

    expect(toastMessages()).toContain('Rules saved');
    expect(button(element, 'Save rules').disabled).toBe(true);
  });

  it('shows the rules with one state', async () => {
    const element = await render(ruleDefinitions(), 200, serverSettings(), { status: 'Disabled' });

    expect([...element.querySelectorAll('tbody code')].map((c) => c.textContent)).toEqual([
      'csharp/cognitive-complexity',
    ]);
  });

  it('lists the plugins and the ones left out', async () => {
    const element = await render(ruleDefinitions());

    const items = [...element.querySelectorAll('[data-test="plugins"] li')];
    expect(items.map((item) => item.querySelector('code')?.textContent)).toEqual([
      'lydius.csharp',
      'lydius.secrets',
    ]);
    expect(items[0].textContent).toContain('1.4.0');
    expect(element.textContent).toContain('/app/plugins');
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('plugin API 2');
  });

  it('starts with the plugins list collapsed, but keeps the plugins left out', async () => {
    localStorage.removeItem('lydius.rules.pluginsCollapsed');
    const element = await render(ruleDefinitions());
    const toggle = element.querySelector<HTMLButtonElement>('[data-test="plugins-toggle"]')!;

    expect(toggle.getAttribute('aria-expanded')).toBe('false');
    expect(element.querySelector('[data-test="plugins"]')).toBeNull();
    expect(element.querySelector('[data-test="plugins-count"]')?.textContent).toContain('2 loaded');
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('plugin API 2');

    toggle.click();
    await fixture.whenStable();

    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    expect(element.querySelectorAll('[data-test="plugins"] li')).toHaveLength(2);
    expect(localStorage.getItem('lydius.rules.pluginsCollapsed')).toBe('false');

    toggle.click();
    await fixture.whenStable();

    expect(element.querySelector('[data-test="plugins"]')).toBeNull();
    expect(localStorage.getItem('lydius.rules.pluginsCollapsed')).toBe('true');
  });

  it('starts with the defaults collapsed, but keeps saving reachable', async () => {
    localStorage.removeItem('lydius.rules.defaultsCollapsed');
    const element = await render(
      ruleDefinitions(),
      200,
      serverSettings({ ruleStates: { 'csharp/weak-hash': 'Disabled' } }),
    );
    const toggle = element.querySelector<HTMLButtonElement>('[data-test="defaults-toggle"]')!;

    expect(toggle.getAttribute('aria-expanded')).toBe('false');
    expect(element.querySelector('[data-test="reset-defaults"]')).toBeNull();
    expect(element.textContent).not.toContain('turned on or off for every project');
    expect(element.querySelector('[data-test="defaults-count"]')?.textContent).toContain(
      '1 changed',
    );
    expect(element.querySelector('[data-test="save"]')).not.toBeNull();

    toggle.click();
    await fixture.whenStable();

    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    expect(element.querySelector('[data-test="reset-defaults"]')).not.toBeNull();
    expect(element.textContent).toContain('1 rule(s) turned on or off for every project');
    expect(localStorage.getItem('lydius.rules.defaultsCollapsed')).toBe('false');
  });

  it('reloads the plugins, then the rules', async () => {
    const element = await render(ruleDefinitions());

    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Reload'))!.click();
    const request = http.expectOne('/api/admin/plugins/reload');
    expect(request.request.method).toBe('POST');
    request.flush({ ...plugins, plugins: plugins.plugins.slice(0, 1), problems: [] });
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    http
      .expectOne('/api/rules')
      .flush(ruleDefinitions().filter((r) => r.pluginId !== 'lydius.secrets'));
    await fixture.whenStable();

    expect(element.querySelectorAll('[data-test="plugins"] li')).toHaveLength(1);
    expect(element.textContent).not.toContain('Secrets (1)');
  });

  it('says when the rules cannot be loaded', async () => {
    const element = await render(null, 500);

    const alerts = [...element.querySelectorAll('[role="alert"]')].map((a) => a.textContent);
    expect(alerts).toContainEqual(expect.stringContaining('Could not load the rules'));
  });

  it('changes the severity of a rule for every project', async () => {
    const element = await render(ruleDefinitions());
    expect(button(element, 'Save rules').disabled).toBe(true);

    await choose(severitySelect(element, 'csharp/weak-hash'), 'Critical');
    // Choosing a rule's own severity is no override.
    await choose(severitySelect(element, 'csharp/sql-injection'), 'High');
    await click(button(element, 'Save rules'));

    const request = http.expectOne('/api/admin/settings');
    expect(request.request.method).toBe('PATCH');
    expect(request.request.body).toEqual({
      ruleStates: {},
      severityOverrides: { 'csharp/weak-hash': 'Critical' },
    });
    request.flush(serverSettings({ severityOverrides: { 'csharp/weak-hash': 'Critical' } }));
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();

    expect(toastMessages()).toContain('Rules saved');
    expect(element.textContent).toContain('1 rule(s) have a severity changed');
    expect(button(element, 'Save rules').disabled).toBe(true);
  });

  it('resets every rule to its own state and severity', async () => {
    const element = await render(
      ruleDefinitions(),
      200,
      serverSettings({
        severityOverrides: { 'csharp/weak-hash': 'Low', 'gone/rule': 'High' },
        ruleStates: { 'csharp/weak-hash': 'Disabled', 'gone/rule': 'Disabled' },
      }),
    );
    const state = () =>
      element.querySelector<HTMLSelectElement>('select[data-state="csharp/weak-hash"]')!;
    expect(severitySelect(element, 'csharp/weak-hash').dataset['value']).toBe('Low');
    expect(state().value).toBe('Disabled');

    await click(button(element, 'Reset all to defaults'));
    expect(severitySelect(element, 'csharp/weak-hash').dataset['value']).toBe('');
    expect(state().value).toBe('Enabled');
    await click(button(element, 'Save rules'));

    // Choices for rules no loaded plugin lists are kept.
    const request = http.expectOne('/api/admin/settings');
    expect(request.request.body).toEqual({
      ruleStates: { 'gone/rule': 'Disabled' },
      severityOverrides: { 'gone/rule': 'High' },
    });
    request.flush(serverSettings({ severityOverrides: { 'gone/rule': 'High' } }));
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  });

  async function click(target: HTMLElement): Promise<void> {
    target.click();
    await fixture.whenStable();
  }

  describe('toolbar', () => {
    const ruleIds = (element: HTMLElement) =>
      [...element.querySelectorAll('tbody code')].map((c) => c.textContent);

    it('searches rule name, id, description and group', async () => {
      const byName = await render(ruleDefinitions(), 200, serverSettings(), { q: 'WEAK' });
      expect(ruleIds(byName)).toEqual(['csharp/weak-hash']);
      expect(byName.textContent).toContain('1 of ');

      const byGroup = await render(ruleDefinitions(), 200, serverSettings(), { q: 'injection' });
      expect(ruleIds(byGroup)).toContain('csharp/sql-injection');
    });

    it('keeps a long list closed, drawing only the groups that are opened', async () => {
      const [template] = ruleDefinitions().filter((r) => r.id === 'csharp/weak-hash');
      const many = Array.from({ length: 60 }, (_, i) => ({ ...template, id: `csharp/r${i}` }));
      const element = await render([...ruleDefinitions(), ...many]);
      expect(ruleIds(element)).toEqual([]);

      await click(button(element, 'C# rules'));
      expect(ruleIds(element)).toEqual([]);
      await click(button(element, 'Injection'));
      expect(ruleIds(element)).toEqual(['csharp/sql-injection']);
      expect(button(element, 'Injection').getAttribute('aria-expanded')).toBe('true');
    });

    it('filters by plugin and type', async () => {
      const element = await render(ruleDefinitions(), 200, serverSettings(), {
        plugin: 'lydius.secrets',
        type: 'code',
      });
      expect(ruleIds(element)).toEqual(['secret/jwt']);
      expect(element.textContent).toContain('1 of 6 rules');
    });

    it('shows the rules of one severity, and says when none match', async () => {
      const high = await render(ruleDefinitions(), 200, serverSettings(), { severity: 'High' });
      expect(ruleIds(high)).toContain('csharp/sql-injection');
      expect(ruleIds(high)).not.toContain('csharp/weak-hash');

      const none = await render(ruleDefinitions(), 200, serverSettings(), { q: 'zzzz' });
      expect(none.textContent).toContain('No rules match these filters.');
    });

    it('shows only the rules set up differently', async () => {
      const element = await render(
        ruleDefinitions(),
        200,
        serverSettings({ severityOverrides: { 'csharp/weak-hash': 'Low' } }),
        { changed: 'true' },
      );

      expect(ruleIds(element)).toEqual(['csharp/weak-hash']);
    });

    it('puts the search, severity, changed filter and clear action in the query string', async () => {
      const element = await render(
        ruleDefinitions(),
        200,
        serverSettings({ severityOverrides: { 'csharp/weak-hash': 'Low' } }),
        { q: 'a', severity: 'Low', changed: 'true' },
      );
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

      const select = [...element.querySelectorAll<HTMLSelectElement>('select')].find((s) =>
        s.closest('label')?.textContent?.includes('Severity'),
      )!;
      select.value = 'High';
      select.dispatchEvent(new Event('change'));
      const checkbox = element.querySelector<HTMLInputElement>('input[type=checkbox]')!;
      checkbox.checked = false;
      checkbox.dispatchEvent(new Event('change'));
      button(element, 'Clear all').click();

      expect(navigate).toHaveBeenCalledWith([], {
        queryParams: { severity: 'High' },
        queryParamsHandling: 'merge',
      });
      expect(navigate).toHaveBeenCalledWith([], {
        queryParams: { changed: null },
        queryParamsHandling: 'merge',
      });
      expect(navigate).toHaveBeenCalledWith([], {
        queryParams: NO_RULE_FILTER,
        queryParamsHandling: 'merge',
      });
    });
  });
});
