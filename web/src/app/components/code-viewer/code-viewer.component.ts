import {
  afterRenderEffect,
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import type { editor } from 'monaco-editor/editor/editor.api';
import { Monaco, MonacoLoaderService } from '../../services/monaco-loader.service';
import { ThemeService } from '../../services/theme.service';

/** Lines `start` to `end` (inclusive) of the file, as numbered in the viewer. */
export interface LineRange {
  readonly start: number;
  readonly end: number;
}

/**
 * Read-only code, shown with the Monaco editor: syntax colouring picked from the file name, line
 * numbers that start at `firstLine` (for an excerpt of a larger file) and highlighted lines.
 * Monaco loads lazily on first use; until then, and if it fails to load, the code is shown as plain text.
 */
@Component({
  selector: 'app-code-viewer',
  templateUrl: './code-viewer.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CodeViewerComponent {
  private readonly loader = inject(MonacoLoaderService);
  private readonly scheme = inject(ThemeService).scheme;

  readonly code = input.required<string>();
  /** File name or path, used to pick the language (`src/Db.cs` → C#). */
  readonly fileName = input('');
  /** Number of the first line of `code` in its file. */
  readonly firstLine = input(1);
  readonly highlight = input<LineRange | null>(null);

  private readonly host = viewChild.required<ElementRef<HTMLElement>>('editor');
  protected readonly ready = signal(false);

  private monaco?: Monaco;
  private editor?: editor.IStandaloneCodeEditor;
  private decorations?: editor.IEditorDecorationsCollection;

  constructor() {
    const destroyRef = inject(DestroyRef);

    this.loader.load().then(
      (monaco) => {
        if (destroyRef.destroyed) return;
        this.monaco = monaco;
        this.ready.set(true);
      },
      () => {
        // Keep the plain-text fallback.
      },
    );

    // Monaco's theme is global; every viewer sets the same one, following the user's theme.
    effect(() => {
      if (!this.ready()) return;
      this.monaco!.editor.setTheme(this.scheme() === 'dark' ? 'vs-dark' : 'vs');
    });

    afterRenderEffect(() => {
      if (!this.ready()) return;
      this.render(this.code(), this.fileName(), this.firstLine(), this.highlight());
    });

    destroyRef.onDestroy(() => {
      this.editor?.getModel()?.dispose();
      this.editor?.dispose();
    });
  }

  private render(code: string, fileName: string, firstLine: number, highlight: LineRange | null) {
    const monaco = this.monaco!;
    const language = languageFor(monaco, fileName);
    const model = this.editor?.getModel();
    if (!this.editor || !model) {
      this.editor = monaco.editor.create(this.host().nativeElement, {
        model: monaco.editor.createModel(code, language),
        readOnly: true,
        domReadOnly: true,
        automaticLayout: true,
        minimap: { enabled: false },
        scrollBeyondLastLine: false,
        scrollbar: { alwaysConsumeMouseWheel: false },
        renderLineHighlight: 'none',
        contextmenu: false,
        folding: false,
        fontSize: 13,
        padding: { top: 8, bottom: 8 },
      });
      this.decorations = this.editor.createDecorationsCollection();
      this.editor.onDidContentSizeChange(() => this.fitHeight());
    } else {
      model.setValue(code);
      monaco.editor.setModelLanguage(model, language);
    }

    const lastLine = firstLine + this.editor.getModel()!.getLineCount() - 1;
    this.editor.updateOptions({
      lineNumbers: (n) => String(n + firstLine - 1),
      lineNumbersMinChars: Math.max(3, String(lastLine).length + 1),
    });

    if (highlight) {
      const start = Math.max(1, highlight.start - firstLine + 1);
      const end = Math.max(start, highlight.end - firstLine + 1);
      this.decorations!.set([
        {
          range: new monaco.Range(start, 1, end, 1),
          options: {
            isWholeLine: true,
            className: 'code-viewer-highlight',
            linesDecorationsClassName: 'code-viewer-highlight-gutter',
          },
        },
      ]);
      this.editor.revealLinesInCenterIfOutsideViewport(start, end);
    } else {
      this.decorations!.clear();
    }

    this.fitHeight();
  }

  /** Grows the editor with its content, up to the element's maximum height; beyond it the editor scrolls. */
  private fitHeight() {
    const element = this.host().nativeElement;
    element.style.height = `${this.editor!.getContentHeight()}px`;
  }
}

/** The Monaco language whose extensions or file names match `fileName`; plain text if none does. */
export function languageFor(monaco: Monaco, fileName: string): string {
  const name = fileName.split('/').pop()?.toLowerCase() ?? '';
  const dot = name.lastIndexOf('.');
  const extension = dot >= 0 ? name.slice(dot) : '';
  const language = monaco.languages
    .getLanguages()
    .find(
      (l) =>
        l.filenames?.some((f) => f.toLowerCase() === name) ||
        (extension && l.extensions?.some((e) => e.toLowerCase() === extension)),
    );
  return language?.id ?? 'plaintext';
}
