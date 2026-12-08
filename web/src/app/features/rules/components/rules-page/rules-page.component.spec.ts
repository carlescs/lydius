import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ruleDefinitions } from '../../../../testing/fixtures';
import { PluginList } from '../../models/plugin.model';
import { RulesPageComponent } from './rules-page.component';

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

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [RulesPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(response: object | null, status = 200): Promise<HTMLElement> {
    fixture = TestBed.createComponent(RulesPageComponent);
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne('/api/rules')
      .flush(response, { status, statusText: status === 200 ? 'OK' : 'Server Error' });
    http.expectOne('/api/admin/plugins').flush(plugins);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('lists the rules by plugin, then dependencies', async () => {
    const element = await render(ruleDefinitions());

    const headings = [...element.querySelectorAll('h3')].map((h) => h.textContent?.trim());
    expect(headings).toEqual(['Plugins', 'C# rules (3)', 'Secrets (1)', 'Dependencies (1)']);
    const rows = [...element.querySelectorAll('tbody tr')];
    expect(rows.map((row) => row.querySelector('code')?.textContent)).toEqual([
      'csharp/sql-injection',
      'csharp/weak-hash',
      'csharp/complexity',
      'secret/jwt',
      'sca/vulnerable-dependency',
    ]);
    expect(rows[0].querySelector('a')?.getAttribute('href')).toBe(
      'https://cwe.mitre.org/data/definitions/89.html',
    );
    expect(rows[0].querySelector('app-severity-badge')?.textContent).toContain('High');
    const parameters = [...rows[2].querySelectorAll('[data-test="parameter"]')].map(
      (el) => el.textContent?.trim(),
    );
    expect(parameters).toEqual([
      'Setting · Calculation: Cyclomatic (Cyclomatic, Cognitive)',
      'Setting · Maximum complexity: 15 (1 to 1000)',
    ]);
    expect(rows[4].textContent).toContain('Per advisory');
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

    expect(element.querySelectorAll('[data-test="plugins"] li').length).toBe(1);
    expect(element.textContent).not.toContain('Secrets (1)');
  });

  it('says when the rules cannot be loaded', async () => {
    const element = await render(null, 500);

    const alerts = [...element.querySelectorAll('[role="alert"]')].map((a) => a.textContent);
    expect(alerts).toContainEqual(expect.stringContaining('Could not load the rules'));
  });
});
