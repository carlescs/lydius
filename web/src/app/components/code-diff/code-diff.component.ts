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
import { Monaco, MonacoLoaderService, DARK_THEME } from '../../services/monaco-loader.service';
import { ThemeService } from '../../services/theme.service';
import { languageFor, LineRange } from '../code-viewer/code-viewer.component';

/**
 * Two versions of a piece of code side by side, with what changed marked: Monaco's read-only diff
 * editor (inline on narrow screens). Each side numbers its lines from its own first line, as both are
 * excerpts of a larger file, and `highlight` marks lines of the original. Monaco loads lazily on first
 * use; until then, and if it fails to load, both versions are shown as plain text.
 */
@Component({
  selector: 'app-code-diff',
  templateUrl: './code-diff.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CodeDiffComponent {
  private readonly loader = inject(MonacoLoaderService);
  private readonly scheme = inject(ThemeService).scheme;

  readonly original = input.required<string>();
  readonly modified = input.required<string>();
  /** File name or path, used to pick the language. */
  readonly fileName = input('');
  /** Numbers of the first lines of `original` and `modified` in their files. */
  readonly originalFirstLine = input(1);
  readonly modifiedFirstLine = input(1);
  /** Lines of the original to mark, as numbered in its file. */
  readonly highlight = input<LineRange | null>(null);

  private readonly host = viewChild.required<ElementRef<HTMLElement>>('editor');
  protected readonly ready = signal(false);

  private monaco?: Monaco;
  private diffEditor?: editor.IStandaloneDiffEditor;
  private decorations?: editor.IEditorDecorationsCollection;

  constructor() {
    const destroyRef = inject(DestroyRef);

    void this.loadMonaco(destroyRef);

    effect(() => {
      if (!this.ready()) return;
      this.monaco!.editor.setTheme(this.scheme() === 'dark' ? DARK_THEME : 'vs');
    });

    afterRenderEffect(() => {
      if (!this.ready()) return;
      this.render(
        this.original(),
        this.modified(),
        this.fileName(),
        this.originalFirstLine(),
        this.modifiedFirstLine(),
        this.highlight(),
      );
    });

    destroyRef.onDestroy(() => {
      const model = this.diffEditor?.getModel();
      this.diffEditor?.dispose();
      model?.original.dispose();
      model?.modified.dispose();
    });
  }

  private async loadMonaco(destroyRef: DestroyRef): Promise<void> {
    let monaco: Monaco;
    try {
      monaco = await this.loader.load();
    } catch {
      return; // Keep the plain-text fallback.
    }
    if (destroyRef.destroyed) return;
    this.monaco = monaco;
    this.ready.set(true);
  }

  private render(
    original: string,
    modified: string,
    fileName: string,
    originalFirstLine: number,
    modifiedFirstLine: number,
    highlight: LineRange | null,
  ) {
    const monaco = this.monaco!;
    const language = languageFor(monaco, fileName);
    const model = this.diffEditor?.getModel();
    if (!this.diffEditor || !model) {
      this.diffEditor = monaco.editor.createDiffEditor(this.host().nativeElement, {
        readOnly: true,
        domReadOnly: true,
        originalEditable: false,
        automaticLayout: true,
        minimap: { enabled: false },
        scrollBeyondLastLine: false,
        scrollbar: { alwaysConsumeMouseWheel: false },
        renderLineHighlight: 'none',
        renderOverviewRuler: false,
        enableSplitViewResizing: false,
        useInlineViewWhenSpaceIsLimited: true,
        contextmenu: false,
        folding: false,
        fontSize: 13,
        padding: { top: 8, bottom: 8 },
      });
      this.diffEditor.setModel({
        original: monaco.editor.createModel(original, language),
        modified: monaco.editor.createModel(modified, language),
      });
      this.decorations = this.diffEditor.getOriginalEditor().createDecorationsCollection();
      this.diffEditor.onDidUpdateDiff(() => this.fitHeight());
    } else {
      for (const [side, value] of [
        [model.original, original],
        [model.modified, modified],
      ] as const) {
        side.setValue(value);
        monaco.editor.setModelLanguage(side, language);
      }
    }

    this.numberLines(this.diffEditor.getOriginalEditor(), original, originalFirstLine);
    this.numberLines(this.diffEditor.getModifiedEditor(), modified, modifiedFirstLine);

    if (highlight) {
      const start = Math.max(1, highlight.start - originalFirstLine + 1);
      const end = Math.max(start, highlight.end - originalFirstLine + 1);
      this.decorations!.set([
        {
          range: new monaco.Range(start, 1, end, 1),
          options: {
            isWholeLine: true,
            linesDecorationsClassName: 'code-viewer-highlight-gutter',
          },
        },
      ]);
    } else {
      this.decorations!.clear();
    }

    this.fitHeight();
  }

  private numberLines(side: editor.ICodeEditor, code: string, firstLine: number) {
    const lastLine = firstLine + code.split('\n').length - 1;
    side.updateOptions({
      lineNumbers: (n) => String(n + firstLine - 1),
      lineNumbersMinChars: Math.max(3, String(lastLine).length + 1),
    });
  }

  /** Grows the editor with the taller side, up to the element's maximum height; beyond it the editor scrolls. */
  private fitHeight() {
    const height = Math.max(
      this.diffEditor!.getOriginalEditor().getContentHeight(),
      this.diffEditor!.getModifiedEditor().getContentHeight(),
    );
    this.host().nativeElement.style.height = `${height}px`;
  }
}
