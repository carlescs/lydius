import { TestBed } from '@angular/core/testing';
import { provideFakeMonaco } from '../../testing/monaco';
import {
  CodeAnnotation,
  CodeGutterBadge,
  CodeLineBadge,
  CodeViewerComponent,
  LineRange,
} from './code-viewer.component';

describe('CodeViewerComponent', () => {
  async function render(
    inputs: {
      code: string;
      fileName?: string;
      firstLine?: number;
      highlight?: LineRange | null;
      annotations?: readonly CodeAnnotation[];
      lineBadges?: readonly CodeLineBadge[];
      gutterBadges?: readonly CodeGutterBadge[];
      focusLine?: { readonly line: number; readonly nonce: number } | null;
    },
    options: { fail?: boolean } = {},
  ) {
    const monaco = provideFakeMonaco(options);
    TestBed.configureTestingModule({ providers: monaco.providers });
    const fixture = TestBed.createComponent(CodeViewerComponent);
    for (const [name, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(name, value);
    }
    await fixture.whenStable();
    fixture.detectChanges();
    return { fixture, editors: monaco.editors, element: fixture.nativeElement as HTMLElement };
  }

  it('shows the code read-only, with the language picked from the file name', async () => {
    const { editors, element } = await render({ code: 'class A { }', fileName: 'src/Billing.cs' });

    expect(editors).toHaveLength(1);
    expect(editors[0].value).toBe('class A { }');
    expect(editors[0].language).toBe('csharp');
    expect(editors[0].options['readOnly']).toBe(true);
    expect(element.querySelector('[data-testid="code-fallback"]')).toBeNull();
  });

  it('matches file names and falls back to plain text', async () => {
    expect(
      (await render({ code: 'FROM x', fileName: 'deploy/Dockerfile' })).editors[0].language,
    ).toBe('dockerfile');
    TestBed.resetTestingModule();
    expect((await render({ code: 'x', fileName: 'notes.unknown' })).editors[0].language).toBe(
      'plaintext',
    );
  });

  it('numbers lines from the first line and highlights the given ones', async () => {
    const { editors } = await render({
      code: 'a\nb\nc\nd\ne',
      fileName: 'a.cs',
      firstLine: 98,
      highlight: { start: 100, end: 101 },
    });

    const lineNumbers = editors[0].options['lineNumbers'] as (n: number) => string;
    expect(lineNumbers(1)).toBe('98');
    expect(lineNumbers(5)).toBe('102');
    expect(editors[0].options['lineNumbersMinChars']).toBe(4);
    expect(editors[0].decorations).toHaveLength(1);
    expect(editors[0].decorations[0].range).toEqual(
      expect.objectContaining({ startLineNumber: 3, endLineNumber: 4 }),
    );
    expect(editors[0].decorations[0].options['className']).toBe('code-viewer-highlight');
  });

  it('renders inline token annotations and grouped end-of-line badges, and reveals focusLine', async () => {
    const { fixture, editors } = await render({
      code: 'void M(bool b)\n{\n  if (b && true) { }\n}',
      fileName: 'a.cs',
      firstLine: 10,
      annotations: [
        { line: 12, column: 3, length: 2, label: 'if', tooltip: '+1 (if)' },
        { line: 12, column: 9, length: 2, label: '&&', tooltip: '+1 (&&)', active: true },
      ],
    });

    const inline = editors[0].decorations.filter((d) => d.options['inlineClassName']);
    expect(inline).toHaveLength(2);
    expect(inline[0].options['inlineClassName']).toBe('code-viewer-point');
    expect(inline[1].options['inlineClassName']).toBe('code-viewer-point-active');

    const badge = editors[0].decorations.find((d) => d.options['after']);
    expect((badge?.options['after'] as { content: string }).content).toBe('  · +2 (if, &&)');

    fixture.componentRef.setInput('focusLine', { line: 12, nonce: 1 });
    fixture.detectChanges();

    expect(editors[0].revealedLines).toEqual([3]);
  });

  it('renders explicit lineBadges and highlights over-limit lines in red', async () => {
    const { editors } = await render({
      code: 'void M(bool b)\n{\n  if (b) { }\n}',
      fileName: 'a.cs',
      firstLine: 10,
      annotations: [{ line: 12, column: 3, length: 2, label: 'if', overLimit: true }],
      lineBadges: [
        { line: 10, text: '  · 1 (base)' },
        { line: 12, text: '  · +1 (if) · sum 2', overLimit: true },
      ],
    });

    const token = editors[0].decorations.find(
      (d) => d.options['inlineClassName'] === 'code-viewer-point-over',
    );
    expect(token).toBeTruthy();

    const badges = editors[0].decorations.filter((d) => d.options['after']);
    expect(badges.map((b) => (b.options['after'] as { content: string }).content)).toEqual([
      '  · 1 (base)',
      '  · +1 (if) · sum 2',
    ]);
    expect(badges[0].options['className']).toBeUndefined();
    expect(badges[1].options['className']).toBe('code-viewer-line-over');
    expect(badges[1].options['linesDecorationsClassName']).toBe('code-viewer-line-over-gutter');
    expect((badges[1].options['after'] as { inlineClassName: string }).inlineClassName).toBe(
      'code-viewer-point-badge-over',
    );
  });

  it('renders gutterBadges in the glyph margin and updates them when inputs change', async () => {
    const { fixture, editors } = await render({
      code: 'void M(bool b)\n{\n  if (b) { }\n}',
      fileName: 'a.cs',
      firstLine: 10,
      gutterBadges: [
        { line: 9, text: '+9', tooltip: 'out of range' },
        { line: 11, text: '+1', tooltip: '+1 (if)' },
        { line: 12, text: '+2', tooltip: '+2 (if, &&)', overLimit: true },
      ],
    });

    expect(editors[0].options['glyphMargin']).toBe(true);
    expect(editors[0].options['lineNumbersMinChars']).toBe(4);
    expect(editors[0].glyphWidgets).toHaveLength(2);

    const pills = editors[0].glyphWidgets.map((w) =>
      w.domNode.querySelector('.code-viewer-gutter-badge'),
    );
    expect(pills.map((p) => p?.textContent)).toEqual(['+1', '+2']);
    expect(pills[0]?.getAttribute('title')).toBe('+1 (if)');
    expect(pills[0]?.classList.contains('code-viewer-gutter-badge-over')).toBe(false);
    expect(pills[1]?.classList.contains('code-viewer-gutter-badge-over')).toBe(true);
    expect(editors[0].glyphWidgets[0].position.range).toEqual(
      expect.objectContaining({ startLineNumber: 2, endLineNumber: 2 }),
    );
    expect(editors[0].glyphWidgets[1].position.range).toEqual(
      expect.objectContaining({ startLineNumber: 3, endLineNumber: 3 }),
    );

    fixture.componentRef.setInput('gutterBadges', [
      { line: 12, text: '+2', tooltip: '+2 (if, &&)', active: true },
    ]);
    fixture.detectChanges();

    expect(editors[0].glyphWidgets).toHaveLength(1);
    const updatedPill = editors[0].glyphWidgets[0].domNode.querySelector(
      '.code-viewer-gutter-badge',
    );
    expect(updatedPill?.classList.contains('code-viewer-gutter-badge-active')).toBe(true);

    fixture.componentRef.setInput('gutterBadges', []);
    fixture.detectChanges();

    expect(editors[0].options['glyphMargin']).toBe(false);
    expect(editors[0].glyphWidgets).toEqual([]);
  });

  it('updates the same editor when the code changes and disposes it when destroyed', async () => {
    const { fixture, editors } = await render({ code: 'one', fileName: 'a.cs' });

    fixture.componentRef.setInput('code', 'two');
    fixture.componentRef.setInput('fileName', 'a.json');
    fixture.componentRef.setInput('highlight', null);
    fixture.detectChanges();
    fixture.destroy();

    expect(editors).toHaveLength(1);
    expect(editors[0].value).toBe('two');
    expect(editors[0].language).toBe('json');
    expect(editors[0].decorations).toEqual([]);
    expect(editors[0].disposed).toBe(true);
  });

  it('shows plain text until Monaco loads, and if it cannot', async () => {
    const { editors, element } = await render({ code: 'var x = 1;' }, { fail: true });

    expect(editors).toHaveLength(0);
    expect(element.querySelector('[data-testid="code-fallback"]')?.textContent).toContain(
      'var x = 1;',
    );
  });
});
