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

/** An inline marker on a specific line/column (e.g. a cyclomatic complexity decision point). */
export interface CodeAnnotation {
  readonly line: number;
  readonly column?: number | null;
  readonly length?: number;
  readonly label: string;
  readonly tooltip?: string;
  readonly active?: boolean;
  readonly overLimit?: boolean;
}

/** An end-of-line badge shown after the code on a specific line. */
export interface CodeLineBadge {
  readonly line: number;
  readonly text: string;
  readonly overLimit?: boolean;
  readonly active?: boolean;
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
  readonly annotations = input<readonly CodeAnnotation[]>([]);
  readonly lineBadges = input<readonly CodeLineBadge[]>([]);
  readonly focusLine = input<{ readonly line: number; readonly nonce: number } | null>(null);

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
      this.render(
        this.code(),
        this.fileName(),
        this.firstLine(),
        this.highlight(),
        this.annotations(),
        this.lineBadges(),
      );
    });

    afterRenderEffect(() => {
      const focus = this.focusLine();
      if (!this.ready() || !focus || !this.editor) return;
      const lineCount = this.editor.getModel()?.getLineCount() ?? 0;
      const rel = focus.line - this.firstLine() + 1;
      if (rel >= 1 && rel <= lineCount) {
        this.editor.revealLineInCenter(rel);
      }
    });

    destroyRef.onDestroy(() => {
      this.editor?.getModel()?.dispose();
      this.editor?.dispose();
    });
  }

  private render(
    code: string,
    fileName: string,
    firstLine: number,
    highlight: LineRange | null,
    annotations: readonly CodeAnnotation[],
    lineBadges: readonly CodeLineBadge[],
  ) {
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

    const currentModel = this.editor.getModel()!;
    const lineCount = currentModel.getLineCount();
    const lastLine = firstLine + lineCount - 1;
    this.editor.updateOptions({
      lineNumbers: (n) => String(n + firstLine - 1),
      lineNumbersMinChars: Math.max(3, String(lastLine).length + 1),
    });

    const nextDecorations: editor.IModelDeltaDecoration[] = [];

    if (highlight) {
      const start = Math.max(1, highlight.start - firstLine + 1);
      const end = Math.max(start, highlight.end - firstLine + 1);
      nextDecorations.push({
        range: new monaco.Range(start, 1, end, 1),
        options: {
          isWholeLine: true,
          className: 'code-viewer-highlight',
          linesDecorationsClassName: 'code-viewer-highlight-gutter',
        },
      });
      this.editor.revealLinesInCenterIfOutsideViewport(start, end);
    }

    const byLine = new Map<number, CodeAnnotation[]>();
    if (annotations.length > 0) {
      for (const ann of annotations) {
        const rel = ann.line - firstLine + 1;
        if (rel < 1 || rel > lineCount) continue;
        const maxCol = currentModel.getLineMaxColumn(rel);
        if (ann.column && ann.column >= 1 && ann.column < maxCol) {
          const endCol = Math.min(maxCol, ann.column + (ann.length ?? 1));
          nextDecorations.push({
            range: new monaco.Range(rel, ann.column, rel, endCol),
            options: {
              inlineClassName: ann.active
                ? 'code-viewer-point-active'
                : ann.overLimit
                  ? 'code-viewer-point-over'
                  : 'code-viewer-point',
              hoverMessage: ann.tooltip ? { value: ann.tooltip } : undefined,
            },
          });
        }
        const list = byLine.get(rel);
        if (list) {
          list.push(ann);
        } else {
          byLine.set(rel, [ann]);
        }
      }
    }

    if (lineBadges.length > 0) {
      for (const badge of lineBadges) {
        const rel = badge.line - firstLine + 1;
        if (rel < 1 || rel > lineCount) continue;
        const maxCol = currentModel.getLineMaxColumn(rel);
        nextDecorations.push({
          range: new monaco.Range(rel, maxCol, rel, maxCol),
          options: {
            isWholeLine: Boolean(badge.active || badge.overLimit),
            className: badge.active
              ? 'code-viewer-point-active'
              : badge.overLimit
                ? 'code-viewer-line-over'
                : undefined,
            linesDecorationsClassName: badge.overLimit ? 'code-viewer-line-over-gutter' : undefined,
            after: {
              content: badge.text,
              inlineClassName: badge.overLimit
                ? 'code-viewer-point-badge-over'
                : 'code-viewer-point-badge',
            },
          },
        });
      }
    } else if (byLine.size > 0) {
      for (const [rel, group] of byLine) {
        const maxCol = currentModel.getLineMaxColumn(rel);
        const labels = group.map((g) => g.label).join(', ');
        const anyActive = group.some((g) => g.active);
        const anyOver = group.some((g) => g.overLimit);
        nextDecorations.push({
          range: new monaco.Range(rel, maxCol, rel, maxCol),
          options: {
            isWholeLine: anyActive || anyOver,
            className: anyActive
              ? 'code-viewer-point-active'
              : anyOver
                ? 'code-viewer-line-over'
                : undefined,
            linesDecorationsClassName: anyOver ? 'code-viewer-line-over-gutter' : undefined,
            after: {
              content: `  · +${group.length} (${labels})`,
              inlineClassName: anyOver ? 'code-viewer-point-badge-over' : 'code-viewer-point-badge',
            },
          },
        });
      }
    }

    if (nextDecorations.length > 0) {
      this.decorations!.set(nextDecorations);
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
