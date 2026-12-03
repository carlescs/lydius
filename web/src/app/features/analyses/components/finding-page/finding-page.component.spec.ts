import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { analysisSummary } from '../../../../testing/fixtures';
import { FakeEditor, provideFakeMonaco } from '../../../../testing/monaco';
import { FindingDetail } from '../../models/finding.model';
import { FindingPageComponent } from './finding-page.component';

describe('FindingPageComponent', () => {
  let http: HttpTestingController;
  let editors: FakeEditor[];

  const detail: FindingDetail = {
    finding: {
      id: 7,
      fingerprint: 'ab'.repeat(32),
      ruleId: 'csharp/sql-injection',
      kind: 'Sast',
      severity: 'High',
      filePath: 'src/Data/OrderRepository.cs',
      line: 12,
      message: 'SQL built from a string.',
      helpUri: 'https://cwe.mitre.org/data/definitions/89.html',
      isNew: true,
    },
    endLine: 13,
    snippet: { startLine: 8, text: 'a\nb\nc\nd\nvar sql = "SELECT " +\n  name;\ne' },
    dependencyPaths: [],
    analysis: analysisSummary({ id: 'a2', branchName: 'feature/x', commitSha: 'abcdef0123456' }),
    projectId: 'p1',
    projectName: 'alpha',
  };

  beforeEach(() => {
    const monaco = provideFakeMonaco();
    editors = monaco.editors;
    TestBed.configureTestingModule({
      imports: [FindingPageComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        monaco.providers,
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function render(body: FindingDetail | null = detail) {
    const fixture = TestBed.createComponent(FindingPageComponent);
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('findingId', '7');
    fixture.detectChanges();
    TestBed.tick();
    const request = http.expectOne('/api/analyses/a2/findings/7');
    if (body) {
      request.flush(body);
    } else {
      request.flush('', { status: 404, statusText: 'Not Found' });
    }
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows the finding with links back to its analysis', async () => {
    const element = await render();

    expect(element.querySelector('h1')?.textContent).toContain('csharp/sql-injection');
    expect(element.querySelector('h1')?.textContent).toContain('New');
    expect(element.textContent).toContain('SQL built from a string.');
    expect(element.textContent).toContain('src/Data/OrderRepository.cs:12-13');
    const links = [...element.querySelectorAll('.breadcrumb a')].map((a) => a.getAttribute('href'));
    expect(links).toEqual([
      '/projects',
      '/projects/p1',
      '/projects/p1?branch=feature%2Fx',
      '/analyses/a2',
    ]);
  });

  it('shows the affected code with the finding lines highlighted', async () => {
    await render();

    expect(editors.length).toBe(1);
    expect(editors[0].value).toBe(detail.snippet!.text);
    expect(editors[0].language).toBe('csharp');
    expect((editors[0].options['lineNumbers'] as (n: number) => string)(1)).toBe('8');
    expect(editors[0].decorations[0].range).toEqual(
      expect.objectContaining({ startLineNumber: 5, endLineNumber: 6 }),
    );
  });

  it('explains why there is no code', async () => {
    const withoutCode = await render({ ...detail, snippet: null });
    expect(withoutCode.textContent).toContain('did not upload code');
    expect(editors.length).toBe(0);
  });

  it('says when a finding has no line', async () => {
    const element = await render({
      ...detail,
      finding: { ...detail.finding, kind: 'Secret', line: null },
      endLine: null,
      snippet: null,
    });

    expect(element.textContent).toContain('not tied to a line of code');
  });

  const vulnerable: FindingDetail = {
    ...detail,
    finding: {
      ...detail.finding,
      ruleId: 'GHSA-xvch-5gv4-984h',
      kind: 'Sca',
      filePath: 'web/package-lock.json',
      line: null,
    },
    endLine: null,
    snippet: null,
    dependencyPaths: [
      [{ name: 'minimist', version: '1.2.5' }],
      [
        { name: '@acme/widgets', version: '2.1.0' },
        { name: 'mkdirp', version: '0.5.1' },
        { name: 'minimist', version: '0.0.8' },
      ],
      [
        { name: 'My.Library', version: null },
        { name: 'minimist', version: '1.2.5' },
      ],
    ],
  };

  it('shows how a vulnerable dependency gets into the project', async () => {
    const element = await render(vulnerable);

    expect(element.querySelector('h2')?.textContent?.trim()).toBe('Dependency paths');
    expect(element.textContent).toContain('web/package-lock.json');
    const paths = [...element.querySelectorAll('[data-testid="dependency-paths"] > li')].map((li) =>
      [...li.querySelectorAll('code')].map((code) => code.textContent?.trim()),
    );
    expect(paths).toEqual([
      ['minimist@1.2.5'],
      ['@acme/widgets@2.1.0', 'mkdirp@0.5.1', 'minimist@0.0.8'],
      ['My.Library', 'minimist@1.2.5'],
    ]);
    const items = element.querySelectorAll('[data-testid="dependency-paths"] > li');
    expect(items[0].textContent).toContain('(direct dependency)');
    expect(items[1].textContent).not.toContain('(direct dependency)');
    expect(items[2].textContent).toContain('(project)');
    expect(element.textContent).not.toContain('Affected code');
    expect(editors.length).toBe(0);
  });

  it('explains a vulnerable dependency without paths', async () => {
    const element = await render({ ...vulnerable, dependencyPaths: [] });

    expect(element.textContent).toContain('did not say how the package gets into the project');
    expect(element.querySelector('[data-testid="dependency-paths"]')).toBeNull();
  });

  it('reports a finding that cannot be loaded', async () => {
    expect((await render(null)).textContent).toContain('Could not load this finding.');
  });
});
