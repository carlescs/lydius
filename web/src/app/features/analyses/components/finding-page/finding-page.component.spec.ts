import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { clickDialogButton, hasOpenDialog, openDialog } from '../../../../testing/dialogs';
import { analysisSummary } from '../../../../testing/fixtures';
import { FakeEditor, provideFakeMonaco } from '../../../../testing/monaco';
import { RuleDefinition } from '../../../rules/models/rule.model';
import { FindingDetail, FindingItem, FindingsPage } from '../../models/finding.model';
import { FindingPageComponent } from './finding-page.component';
import { toastMessages } from '../../../../testing/toasts';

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

  function listPage(items: readonly FindingItem[], page = 1, total = items.length): FindingsPage {
    return {
      items,
      total,
      page,
      pageSize: 50,
      facets: { severities: [], rules: [], newCount: 0, total, dismissedCount: 0 },
    };
  }

  /** Renders the page: the finding, the rules (none known by default) and the list it is on (only it). */
  let fixture: ComponentFixture<FindingPageComponent>;

  async function render(
    body: FindingDetail | null = detail,
    options: {
      readonly rules?: readonly RuleDefinition[];
      readonly list?: FindingsPage;
      readonly query?: Record<string, string>;
      /** Neighbouring list pages the page asks for when the finding is at an edge of its own. */
      readonly neighbours?: readonly FindingsPage[];
    } = {},
  ) {
    fixture = TestBed.createComponent(FindingPageComponent);
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('findingId', '7');
    for (const [name, value] of Object.entries(options.query ?? {})) {
      fixture.componentRef.setInput(name, value);
    }
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/rules').flush(options.rules ?? []);
    const request = http.expectOne('/api/analyses/a2/findings/7');
    if (body) {
      request.flush(body);
      await settle();
      http
        .expectOne((r) => r.url === '/api/analyses/a2/findings')
        .flush(options.list ?? listPage([body.finding]));
      if (options.neighbours?.length) {
        await settle();
        for (const neighbour of options.neighbours) {
          http
            .expectOne(
              (r) =>
                r.url === '/api/analyses/a2/findings' &&
                r.params.get('page') === String(neighbour.page),
            )
            .flush(neighbour);
        }
      }
    } else {
      request.flush('', { status: 404, statusText: 'Not Found' });
    }
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  async function settle(): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  }

  function button(element: HTMLElement, text: string): HTMLButtonElement | undefined {
    return [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === text);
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
      '/projects/p1/analyses/a2',
    ]);
  });

  const sqlRule: RuleDefinition = {
    id: 'csharp/sql-injection',
    kind: 'Sast',
    name: 'SQL injection',
    description: 'Queries built by concatenating strings let input change the query.',
    severity: 'High',
    helpUri: null,
    pluginId: 'csharp',
    pluginName: 'C#',
    group: 'Security',
    parameters: [],
  };

  it('names the rule and explains it, with the technical details folded away', async () => {
    const element = await render(detail, { rules: [sqlRule] });

    expect(element.querySelector('h1')?.textContent).toContain('SQL injection');
    const subtitle = element.querySelector('h1 + p')?.textContent?.replace(/\s+/g, ' ');
    expect(subtitle).toContain('Code issue · csharp/sql-injection');
    const help = element.querySelector('[data-testid="rule-help"]')!;
    expect(help.textContent).toContain('let input change the query');
    expect(help.querySelector('a')?.getAttribute('href')).toBe(detail.finding.helpUri);
    expect(element.querySelector('details')?.textContent).toContain(detail.finding.fingerprint);
  });

  it('links to the list it was opened from and to the findings around it', async () => {
    const item = (id: number): FindingItem => ({ ...detail.finding, id });
    const element = await render(detail, {
      query: { severity: 'High', page: '2' },
      list: listPage([item(6), item(7), item(8)], 2, 103),
    });

    const nav = element.querySelector('[data-testid="finding-nav"]')!;
    const hrefs = [...nav.querySelectorAll('a')].map((a) => a.getAttribute('href'));
    expect(hrefs).toEqual([
      '/projects/p1/analyses/a2?tab=findings&severity=High&page=2',
      '/projects/p1/analyses/a2/findings/6?tab=findings&severity=High&page=2',
      '/projects/p1/analyses/a2/findings/8?tab=findings&severity=High&page=2',
    ]);
    expect(nav.textContent).toContain('52 of 103');

    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    document.body.dispatchEvent(new KeyboardEvent('keydown', { key: 'j', bubbles: true }));
    expect(navigate).toHaveBeenLastCalledWith(
      ['/projects', 'p1', 'analyses', 'a2', 'findings', 8],
      {
        queryParams: expect.objectContaining({ severity: 'High', page: 2 }),
      },
    );
    document.body.dispatchEvent(new KeyboardEvent('keydown', { key: 'k', bubbles: true }));
    expect(navigate).toHaveBeenLastCalledWith(
      ['/projects', 'p1', 'analyses', 'a2', 'findings', 6],
      {
        queryParams: expect.objectContaining({ severity: 'High', page: 2 }),
      },
    );
  });

  it('moves focus to the heading of the finding that j opens', async () => {
    const item = (id: number): FindingItem => ({ ...detail.finding, id });
    const element = await render(detail, { list: listPage([item(7), item(8)]) });
    document.body.appendChild(element);
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    document.body.dispatchEvent(new KeyboardEvent('keydown', { key: 'j', bubbles: true }));
    fixture.componentRef.setInput('findingId', '8');
    fixture.detectChanges();
    TestBed.tick();
    http
      .expectOne('/api/analyses/a2/findings/8')
      .flush({ ...detail, finding: { ...detail.finding, id: 8 } });
    await settle();
    http
      .expectOne((r) => r.url === '/api/analyses/a2/findings')
      .flush(listPage([item(7), item(8)]));
    await settle();
    fixture.detectChanges();

    expect(document.activeElement).toBe(element.querySelector('h1'));
    element.remove();
  });

  it('finds the next finding on the next page of the list', async () => {
    const item = (id: number): FindingItem => ({ ...detail.finding, id });
    const items = [...Array.from({ length: 49 }, (_, i) => item(100 + i)), item(7)];
    const element = await render(detail, {
      list: listPage(items, 1, 51),
      neighbours: [listPage([item(9)], 2, 51)],
    });

    const next = element.querySelector<HTMLAnchorElement>('a[aria-label="Next finding"]');
    expect(next?.getAttribute('href')).toBe(
      '/projects/p1/analyses/a2/findings/9?tab=findings&page=2',
    );
    expect(element.textContent).toContain('50 of 51');
  });

  it('shows the affected code with the finding lines highlighted', async () => {
    await render();

    expect(editors).toHaveLength(1);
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
    expect(editors).toHaveLength(0);
  });

  it('shows the graphical complexity breakdown and full method when complexity is present', async () => {
    const element = await render({
      ...detail,
      finding: {
        ...detail.finding,
        ruleId: 'csharp/cyclomatic-complexity',
        severity: 'Low',
        line: 10,
        message: "'M' has a cyclomatic complexity of 4, above the maximum of 2.",
      },
      endLine: 10,
      snippet: {
        startLine: 10,
        text: 'void M(bool b, bool c)\n{\n  if (b && c)\n  {\n    return;\n  }\n  if (!b) { }\n}',
      },
      complexity: {
        complexity: 4,
        maximum: 2,
        points: [
          { kind: 'if', line: 12, column: 3 },
          { kind: '&&', line: 12, column: 9 },
          { kind: 'if', line: 16, column: 3 },
        ],
      },
    });

    expect(element.querySelector('[data-testid="complexity-breakdown"]')).toBeTruthy();
    expect(element.textContent).toContain('Full method');
    expect(element.textContent).toContain('Lines 10–17');
    expect(editors).toHaveLength(1);

    const badges = editors[0].decorations.filter((d) => d.options['after']);
    expect(badges.map((b) => (b.options['after'] as { content: string }).content)).toEqual([
      '  · 1 (base)',
      '  · +2 (if, &&) · sum 3',
      '  · +1 (if) · sum 4',
    ]);
    expect(badges[0].options['className']).toBeUndefined();
    expect(badges[1].options['className']).toBe('code-viewer-line-over');
    expect((badges[1].options['after'] as { inlineClassName: string }).inlineClassName).toBe(
      'code-viewer-point-badge-over',
    );

    expect(editors[0].options['glyphMargin']).toBe(true);
    expect(editors[0].glyphWidgets.map((w) => w.position.range.startLineNumber)).toEqual([3, 7]);
    const gutterPills = editors[0].glyphWidgets.map((w) =>
      w.domNode.querySelector('.code-viewer-gutter-badge'),
    );
    expect(gutterPills.map((p) => p?.textContent)).toEqual(['+2', '+1']);
    expect(gutterPills.map((p) => p?.getAttribute('title'))).toEqual([
      '+2 (if, &&) · sum 3',
      '+1 (if) · sum 4',
    ]);
    expect(gutterPills.every((p) => p?.classList.contains('code-viewer-gutter-badge-over'))).toBe(
      true,
    );

    element
      .querySelector('[data-testid="complexity-line-16"]')!
      .dispatchEvent(new MouseEvent('click'));
    TestBed.tick();

    expect(editors[0].revealedLines).toEqual([7]);
    expect(
      editors[0].decorations.some(
        (d) => d.options['inlineClassName'] === 'code-viewer-point-active',
      ),
    ).toBe(true);
    expect(
      editors[0].glyphWidgets[1].domNode
        .querySelector('.code-viewer-gutter-badge')
        ?.classList.contains('code-viewer-gutter-badge-active'),
    ).toBe(true);
  });

  it('shows weighted cognitive complexity badges without a base badge when base is 0', async () => {
    const element = await render({
      ...detail,
      finding: {
        ...detail.finding,
        ruleId: 'csharp/cognitive-complexity',
        severity: 'Low',
        line: 10,
        message: "'M' has a cognitive complexity of 4, above the maximum of 2.",
      },
      endLine: 10,
      snippet: {
        startLine: 10,
        text: 'void M(bool b)\n{\n  if (b)\n  {\n    if (!b) { M(false); }\n  }\n}',
      },
      complexity: {
        complexity: 4,
        maximum: 2,
        base: 0,
        calculation: 'Cognitive',
        points: [
          { kind: 'if', line: 12, column: 3, weight: 1 },
          { kind: 'if', line: 14, column: 5, weight: 2 },
          { kind: 'recursion', line: 14, column: 15, weight: 1 },
        ],
      },
    });

    expect(element.querySelector('[data-testid="complexity-breakdown"]')).toBeTruthy();

    const badges = editors[0].decorations.filter((d) => d.options['after']);
    expect(badges.map((b) => (b.options['after'] as { content: string }).content)).toEqual([
      '  · +1 (if) · sum 1',
      '  · +3 (if, recursion) · sum 4',
    ]);
    expect(badges[0].options['className']).toBeUndefined();
    expect(badges[1].options['className']).toBe('code-viewer-line-over');

    const gutterPills = editors[0].glyphWidgets.map((w) =>
      w.domNode.querySelector('.code-viewer-gutter-badge'),
    );
    expect(gutterPills.map((p) => p?.textContent)).toEqual(['+1', '+3']);
    expect(gutterPills.map((p) => p?.classList.contains('code-viewer-gutter-badge-over'))).toEqual([
      false,
      true,
    ]);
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
    expect(editors).toHaveLength(0);
  });

  it('explains a vulnerable dependency without paths', async () => {
    const element = await render({ ...vulnerable, dependencyPaths: [] });

    expect(element.textContent).toContain('did not say how the package gets into the project');
    expect(element.querySelector('[data-testid="dependency-paths"]')).toBeNull();
  });

  it('reports a finding that cannot be loaded, and loads it again on request', async () => {
    const element = await render(null);
    expect(element.textContent).toContain('Could not load this finding.');

    button(element, 'Try again')!.click();
    TestBed.tick();
    http.expectOne('/api/analyses/a2/findings/7').flush(detail);
    await settle();
    http.expectOne((r) => r.url === '/api/analyses/a2/findings').flush(listPage([detail.finding]));
    await settle();
    expect(element.querySelector('h1')?.textContent).toContain('csharp/sql-injection');
  });

  it('dismisses the finding with a reason and a comment', async () => {
    const element = await render();

    button(element, 'Dismiss')!.click();
    const dialog = await openDialog();
    dialog.querySelector<HTMLInputElement>('input[value="WontFix"]')!.click();
    const comment = dialog.querySelector<HTMLTextAreaElement>('textarea')!;
    comment.value = 'Only used in tests.';
    comment.dispatchEvent(new Event('input'));
    dialog.querySelector('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne('/api/analyses/a2/findings/7/dismissal');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ reason: 'WontFix', comment: 'Only used in tests.' });
    request.flush({
      reason: 'WontFix',
      comment: 'Only used in tests.',
      by: 'ana',
      at: '2026-12-04T10:00:00Z',
    });
    await settle();
    TestBed.tick();

    expect(await hasOpenDialog()).toBe(false);
    const banner = element.querySelector('[data-testid="dismissal"]');
    expect(banner?.textContent).toContain('Dismissed as won’t fix');
    expect(banner?.textContent).toContain('by ana');
    expect(banner?.textContent).toContain('Only used in tests.');
    expect(button(element, 'Dismiss')).toBeUndefined();
    expect(toastMessages()).toContain('Finding dismissed.');
  });

  it('keeps the dismiss dialog open with the API error', async () => {
    const element = await render();

    button(element, 'Dismiss')!.click();
    const dialog = await openDialog();
    dialog.querySelector('form')!.dispatchEvent(new Event('submit'));
    http
      .expectOne('/api/analyses/a2/findings/7/dismissal')
      .flush({ detail: 'Nope.' }, { status: 400, statusText: 'Bad Request' });
    await settle();

    expect(dialog.querySelector('[role="alert"]')?.textContent).toContain('Nope.');
    await clickDialogButton('Cancel');
    expect(await hasOpenDialog()).toBe(false);
    expect(element.querySelector('[data-testid="dismissal"]')).toBeNull();
  });

  it('reopens a dismissed finding after confirmation', async () => {
    const element = await render({
      ...detail,
      finding: {
        ...detail.finding,
        dismissal: {
          reason: 'FalsePositive',
          comment: null,
          by: 'admin key',
          at: '2026-12-04T10:00:00Z',
        },
      },
    });
    expect(element.querySelector('[data-testid="dismissal"]')?.textContent).toContain(
      'Dismissed as false positive',
    );

    button(element, 'Reopen')!.click();
    await clickDialogButton('Cancel');
    http.expectNone('/api/analyses/a2/findings/7/dismissal');

    button(element, 'Reopen')!.click();
    await clickDialogButton('Reopen');
    const request = http.expectOne('/api/analyses/a2/findings/7/dismissal');
    expect(request.request.method).toBe('DELETE');
    request.flush(null, { status: 204, statusText: 'No Content' });
    await settle();
    TestBed.tick();

    expect(element.querySelector('[data-testid="dismissal"]')).toBeNull();
    expect(button(element, 'Dismiss')).toBeTruthy();
  });
});
