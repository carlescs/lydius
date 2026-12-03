import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ruleDefinitions } from '../../../../testing/fixtures';
import { RulesPageComponent } from './rules-page.component';

describe('RulesPageComponent', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [RulesPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(response: object | null, status = 200): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(RulesPageComponent);
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne('/api/rules')
      .flush(response, { status, statusText: status === 200 ? 'OK' : 'Server Error' });
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('lists the rules by kind: code, secrets, then dependencies', async () => {
    const element = await render(ruleDefinitions());

    const headings = [...element.querySelectorAll('h3')].map((h) => h.textContent?.trim());
    expect(headings).toEqual(['Code (C#) (2)', 'Secrets (1)', 'Dependencies (1)']);
    const rows = [...element.querySelectorAll('tbody tr')];
    expect(rows.map((row) => row.querySelector('code')?.textContent)).toEqual([
      'csharp/sql-injection',
      'csharp/weak-hash',
      'secret/jwt',
      'sca/vulnerable-dependency',
    ]);
    expect(rows[0].querySelector('a')?.getAttribute('href')).toBe(
      'https://cwe.mitre.org/data/definitions/89.html',
    );
    expect(rows[0].querySelector('app-severity-badge')?.textContent).toContain('High');
    expect(rows[3].textContent).toContain('Per advisory');
  });

  it('says when the rules cannot be loaded', async () => {
    const element = await render(null, 500);

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Could not load');
  });
});
