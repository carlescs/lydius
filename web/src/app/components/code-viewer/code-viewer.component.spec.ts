import { TestBed } from '@angular/core/testing';
import { provideFakeMonaco } from '../../testing/monaco';
import { CodeViewerComponent, LineRange } from './code-viewer.component';

describe('CodeViewerComponent', () => {
  async function render(
    inputs: { code: string; fileName?: string; firstLine?: number; highlight?: LineRange | null },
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

    expect(editors.length).toBe(1);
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
    expect(editors[0].decorations.length).toBe(1);
    expect(editors[0].decorations[0].range).toEqual(
      expect.objectContaining({ startLineNumber: 3, endLineNumber: 4 }),
    );
    expect(editors[0].decorations[0].options['className']).toBe('code-viewer-highlight');
  });

  it('updates the same editor when the code changes and disposes it when destroyed', async () => {
    const { fixture, editors } = await render({ code: 'one', fileName: 'a.cs' });

    fixture.componentRef.setInput('code', 'two');
    fixture.componentRef.setInput('fileName', 'a.json');
    fixture.componentRef.setInput('highlight', null);
    fixture.detectChanges();
    fixture.destroy();

    expect(editors.length).toBe(1);
    expect(editors[0].value).toBe('two');
    expect(editors[0].language).toBe('json');
    expect(editors[0].decorations).toEqual([]);
    expect(editors[0].disposed).toBe(true);
  });

  it('shows plain text until Monaco loads, and if it cannot', async () => {
    const { editors, element } = await render({ code: 'var x = 1;' }, { fail: true });

    expect(editors.length).toBe(0);
    expect(element.querySelector('[data-testid="code-fallback"]')?.textContent).toContain(
      'var x = 1;',
    );
  });
});
