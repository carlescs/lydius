import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { analysisSummary } from '../../../../testing/fixtures';
import { FakeDiffEditor, FakeEditor, provideFakeMonaco } from '../../../../testing/monaco';
import { FixedFindingDetail } from '../../models/finding.model';
import { FixedFindingPageComponent } from './fixed-finding-page.component';

describe('FixedFindingPageComponent', () => {
  let http: HttpTestingController;
  let editors: FakeEditor[];
  let diffEditors: FakeDiffEditor[];

  const detail: FixedFindingDetail = {
    finding: {
      id: 7,
      fingerprint: 'ab'.repeat(32),
      ruleId: 'csharp/weak-hash',
      kind: 'Sast',
      severity: 'Medium',
      filePath: 'src/Hashing.cs',
      line: 12,
      message: 'MD5 is a weak hash.',
      helpUri: null,
      isNew: false,
    },
    endLine: null,
    before: { startLine: 8, text: 'a\nb\nc\nd\nMD5.HashData(b);\ne' },
    after: { startLine: 9, text: 'a\nb\nc\nd\nSHA256.HashData(b);\ne' },
    fixUploaded: true,
    fileRemoved: false,
    analysis: analysisSummary({ id: 'a2', branchName: 'feature/x', commitSha: 'abcdef0123456' }),
    baselineAnalysisId: 'a1',
    projectId: 'p1',
    projectName: 'alpha',
  };

  beforeEach(() => {
    const monaco = provideFakeMonaco();
    editors = monaco.editors;
    diffEditors = monaco.diffEditors;
    TestBed.configureTestingModule({
      imports: [FixedFindingPageComponent],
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

  async function render(body: FixedFindingDetail | null = detail, status = 404) {
    const fixture = TestBed.createComponent(FixedFindingPageComponent);
    fixture.componentRef.setInput('analysisId', 'a2');
    fixture.componentRef.setInput('findingId', '7');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/rules').flush([]);
    const request = http.expectOne('/api/analyses/a2/fixed/7');
    if (body) {
      request.flush(body);
    } else {
      request.flush('', { status, statusText: 'Error' });
    }
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows the code before and after the fix side by side', async () => {
    const element = await render();

    expect(element.querySelector('h1')?.textContent).toContain('csharp/weak-hash');
    expect(element.querySelector('h1')?.textContent).toContain('Fixed');
    expect(element.textContent).toContain('src/Hashing.cs:12');
    expect(diffEditors).toHaveLength(1);
    const [diff] = diffEditors;
    expect(diff.original.value).toContain('MD5.HashData');
    expect(diff.modified.value).toContain('SHA256.HashData');
    expect((diff.original.options['lineNumbers'] as (n: number) => string)(1)).toBe('8');
    expect((diff.modified.options['lineNumbers'] as (n: number) => string)(1)).toBe('9');
    expect(diff.original.decorations.map((d) => d.range.startLineNumber)).toEqual([5]);
    expect(editors).toHaveLength(0);
  });

  it('links to the baseline finding and the fixing analysis', async () => {
    const element = await render();

    const hrefs = [...element.querySelectorAll('a')].map((a) => a.getAttribute('href'));
    expect(hrefs).toContain('/projects/p1/analyses/a1/findings/7');
    expect(hrefs).toContain('/projects/p1/analyses/a2?tab=fixed');
    expect(hrefs).toContain('/projects/p1/analyses/a2');
  });

  it('says when the fix deleted the file, with the code as it was', async () => {
    const element = await render({ ...detail, after: null, fileRemoved: true });

    expect(element.querySelector('[data-testid="file-removed"]')?.textContent).toContain(
      'deleted src/Hashing.cs',
    );
    expect(diffEditors).toHaveLength(0);
    expect(editors).toHaveLength(1);
    expect(editors[0].value).toContain('MD5.HashData');
  });

  it('shows the code as it was when the fixing scan uploaded no fix', async () => {
    const element = await render({ ...detail, after: null, fixUploaded: false });

    expect(element.querySelector('[data-testid="no-fix"]')?.textContent).toContain('--no-snippets');
    expect(editors).toHaveLength(1);
    expect(diffEditors).toHaveLength(0);
  });

  it('explains that the code that replaced a secret is not uploaded', async () => {
    const element = await render({
      ...detail,
      finding: { ...detail.finding, kind: 'Secret', ruleId: 'secret/aws-access-key' },
      after: null,
      fixUploaded: false,
    });

    expect(element.textContent).toContain('does not upload the code that replaced a secret');
  });

  it('reports a fix that cannot be loaded', async () => {
    const element = await render(null, 500);

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'Could not load this fixed issue.',
    );
  });

  it('says when the fix does not exist any more', async () => {
    const element = await render(null);

    expect(element.querySelector('h1')?.textContent).toBe('Fixed issue not found');
    expect(element.querySelector('[role="alert"]')).toBeNull();
  });
});
