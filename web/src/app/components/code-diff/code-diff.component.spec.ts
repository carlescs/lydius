import { TestBed } from '@angular/core/testing';
import { LineRange } from '../code-viewer/code-viewer.component';
import { provideFakeMonaco } from '../../testing/monaco';
import { CodeDiffComponent } from './code-diff.component';

describe('CodeDiffComponent', () => {
  async function render(
    inputs: {
      original: string;
      modified: string;
      fileName?: string;
      originalFirstLine?: number;
      modifiedFirstLine?: number;
      highlight?: LineRange | null;
    },
    options: { fail?: boolean } = {},
  ) {
    const monaco = provideFakeMonaco(options);
    TestBed.configureTestingModule({ providers: monaco.providers });
    const fixture = TestBed.createComponent(CodeDiffComponent);
    for (const [name, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(name, value);
    }
    await fixture.whenStable();
    fixture.detectChanges();
    return {
      fixture,
      diffEditors: monaco.diffEditors,
      element: fixture.nativeElement as HTMLElement,
    };
  }

  it('compares both versions read-only, in the language of the file', async () => {
    const { diffEditors, element } = await render({
      original: 'MD5.HashData(b);',
      modified: 'SHA256.HashData(b);',
      fileName: 'src/Hashing.cs',
    });

    expect(diffEditors).toHaveLength(1);
    const [diff] = diffEditors;
    expect(diff.original.value).toBe('MD5.HashData(b);');
    expect(diff.modified.value).toBe('SHA256.HashData(b);');
    expect([diff.original.language, diff.modified.language]).toEqual(['csharp', 'csharp']);
    expect(diff.options['readOnly']).toBe(true);
    expect(diff.options['originalEditable']).toBe(false);
    expect(element.querySelector('[data-testid="diff-fallback"]')).toBeNull();
  });

  it('numbers each side from its own first line and marks the original lines', async () => {
    const { diffEditors } = await render({
      original: 'a\nb\nc',
      modified: 'a\nb\nx\nc',
      fileName: 'a.cs',
      originalFirstLine: 10,
      modifiedFirstLine: 30,
      highlight: { start: 11, end: 11 },
    });

    const [diff] = diffEditors;
    const numbers = (side: typeof diff.original) =>
      side.options['lineNumbers'] as (n: number) => string;
    expect(numbers(diff.original)(1)).toBe('10');
    expect(numbers(diff.modified)(1)).toBe('30');
    expect(diff.original.decorations.map((d) => d.range.startLineNumber)).toEqual([2]);
    expect(diff.modified.decorations).toEqual([]);
  });

  it('updates the same editor when the code changes', async () => {
    const { fixture, diffEditors } = await render({ original: 'a', modified: 'b' });

    fixture.componentRef.setInput('modified', 'c');
    fixture.componentRef.setInput('highlight', null);
    await fixture.whenStable();

    expect(diffEditors).toHaveLength(1);
    expect(diffEditors[0].modified.value).toBe('c');
  });

  it('shows both versions as plain text until the editor loads, or if it cannot', async () => {
    const { diffEditors, element } = await render(
      { original: 'before()', modified: 'after()' },
      { fail: true },
    );

    expect(diffEditors).toHaveLength(0);
    const fallback = element.querySelector('[data-testid="diff-fallback"]');
    expect(fallback?.textContent).toContain('before()');
    expect(fallback?.textContent).toContain('after()');
  });

  it('disposes the editor with the component', async () => {
    const { fixture, diffEditors } = await render({ original: 'a', modified: 'b' });

    fixture.destroy();

    expect(diffEditors[0].disposed).toBe(true);
  });
});
