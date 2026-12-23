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

/** Lines `start` to `end` (inclusive) of the file, as numbered in the viewer. */
export interface LineRange {
  readonly start: number;
  readonly end: number;
}

/** An inline marker on a specific line/column (e.g. a complexity point). */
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

/** A badge shown in the editor gutter next to a line's number (e.g. `+2` complexity points). */
export interface CodeGutterBadge {
  readonly line: number;
  readonly text: string;
  readonly tooltip?: string;
  readonly overLimit?: boolean;
  readonly active?: boolean;
}

/** The code on screen, for placing decorations: lines are numbered from `firstLine`. */
interface ShownLines {
  readonly monaco: Monaco;
  readonly model: editor.ITextModel;
  readonly firstLine: number;
}

/** The line's number in the editor, or null when it is not on screen. */
function editorLine({ model, firstLine }: ShownLines, line: number): number | null {
  const rel = line - firstLine + 1;
  return rel >= 1 && rel <= model.getLineCount() ? rel : null;
}

function pointClass(annotation: CodeAnnotation): string {
  if (annotation.active) return 'code-viewer-point-active';
  return annotation.overLimit ? 'code-viewer-point-over' : 'code-viewer-point';
}

/** Marks the text an annotation points at; none without a column on its line. */
function pointDecorations(
  lines: ShownLines,
  annotation: CodeAnnotation,
): editor.IModelDeltaDecoration[] {
  const rel = editorLine(lines, annotation.line);
  const column = annotation.column ?? 0;
  if (rel === null || column < 1) return [];
  const maxColumn = lines.model.getLineMaxColumn(rel);
  if (column >= maxColumn) return [];
  const endColumn = Math.min(maxColumn, column + (annotation.length ?? 1));
  return [
    {
      range: new lines.monaco.Range(rel, column, rel, endColumn),
      options: {
        inlineClassName: pointClass(annotation),
        hoverMessage: annotation.tooltip ? { value: annotation.tooltip } : undefined,
      },
    },
  ];
}

/** One end-of-line badge per annotated line, with the labels of its annotations. */
function annotationBadges(annotations: readonly CodeAnnotation[]): readonly CodeLineBadge[] {
  const byLine = new Map<number, CodeAnnotation[]>();
  for (const annotation of annotations) {
    const group = byLine.get(annotation.line);
    if (group) group.push(annotation);
    else byLine.set(annotation.line, [annotation]);
  }
  return [...byLine].map(([line, group]) => ({
    line,
    text: `  · +${group.length} (${group.map((a) => a.label).join(', ')})`,
    active: group.some((a) => a.active),
    overLimit: group.some((a) => a.overLimit),
  }));
}

function badgeLineClass(badge: CodeLineBadge): string | undefined {
  if (badge.active) return 'code-viewer-point-active';
  return badge.overLimit ? 'code-viewer-line-over' : undefined;
}

function badgeDecorations(lines: ShownLines, badge: CodeLineBadge): editor.IModelDeltaDecoration[] {
  const rel = editorLine(lines, badge.line);
  if (rel === null) return [];
  const maxColumn = lines.model.getLineMaxColumn(rel);
  return [
    {
      range: new lines.monaco.Range(rel, maxColumn, rel, maxColumn),
      options: {
        isWholeLine: Boolean(badge.active || badge.overLimit),
        className: badgeLineClass(badge),
        linesDecorationsClassName: badge.overLimit ? 'code-viewer-line-over-gutter' : undefined,
        after: {
          content: badge.text,
          inlineClassName: badge.overLimit
            ? 'code-viewer-point-badge-over'
            : 'code-viewer-point-badge',
        },
      },
    },
  ];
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
  readonly gutterBadges = input<readonly CodeGutterBadge[]>([]);
  readonly focusLine = input<{ readonly line: number; readonly nonce: number } | null>(null);

  private readonly host = viewChild.required<ElementRef<HTMLElement>>('editor');
  protected readonly ready = signal(false);

  private monaco?: Monaco;
  private editor?: editor.IStandaloneCodeEditor;
  private decorations?: editor.IEditorDecorationsCollection;
  private glyphWidgets: editor.IGlyphMarginWidget[] = [];

  constructor() {
    const destroyRef = inject(DestroyRef);

    void this.loadMonaco(destroyRef);

    // Monaco's theme is global; every viewer sets the same one, following the user's theme.
    effect(() => {
      if (!this.ready()) return;
      this.monaco!.editor.setTheme(this.scheme() === 'dark' ? DARK_THEME : 'vs');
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
        this.gutterBadges(),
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
      for (const widget of this.glyphWidgets) {
        this.editor?.removeGlyphMarginWidget(widget);
      }
      this.glyphWidgets = [];
      this.editor?.getModel()?.dispose();
      this.editor?.dispose();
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
    code: string,
    fileName: string,
    firstLine: number,
    highlight: LineRange | null,
    annotations: readonly CodeAnnotation[],
    lineBadges: readonly CodeLineBadge[],
    gutterBadges: readonly CodeGutterBadge[],
  ) {
    const monaco = this.monaco!;
    const editor = this.showCode(monaco, code, languageFor(monaco, fileName));
    this.showGutterBadges(monaco, editor, firstLine, gutterBadges);

    const lines: ShownLines = { monaco, model: editor.getModel()!, firstLine };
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
      editor.revealLinesInCenterIfOutsideViewport(start, end);
    }
    nextDecorations.push(
      ...annotations.flatMap((annotation) => pointDecorations(lines, annotation)),
      ...(lineBadges.length > 0 ? lineBadges : annotationBadges(annotations)).flatMap((badge) =>
        badgeDecorations(lines, badge),
      ),
    );

    if (nextDecorations.length > 0) {
      this.decorations!.set(nextDecorations);
    } else {
      this.decorations!.clear();
    }

    this.fitHeight();
  }

  /** Shows `code` in the editor, which is created the first time. */
  private showCode(monaco: Monaco, code: string, language: string): editor.IStandaloneCodeEditor {
    const model = this.editor?.getModel();
    if (this.editor && model) {
      model.setValue(code);
      monaco.editor.setModelLanguage(model, language);
      return this.editor;
    }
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
      glyphMargin: false,
      fontSize: 13,
      padding: { top: 8, bottom: 8 },
    });
    this.decorations = this.editor.createDecorationsCollection();
    this.editor.onDidContentSizeChange(() => this.fitHeight());
    return this.editor;
  }

  private showGutterBadges(
    monaco: Monaco,
    editor: editor.IStandaloneCodeEditor,
    firstLine: number,
    gutterBadges: readonly CodeGutterBadge[],
  ): void {
    const lineCount = editor.getModel()!.getLineCount();
    const lastLine = firstLine + lineCount - 1;
    const visible = gutterBadges
      .map((badge) => ({ badge, rel: badge.line - firstLine + 1 }))
      .filter(({ rel }) => rel >= 1 && rel <= lineCount);
    const hasBadges = visible.length > 0;

    editor.updateOptions({
      glyphMargin: hasBadges,
      lineNumbers: (n) => String(n + firstLine - 1),
      lineNumbersMinChars: Math.max(
        hasBadges ? 4 : 3,
        String(lastLine).length + (hasBadges ? 2 : 1),
      ),
    });

    for (const widget of this.glyphWidgets) {
      editor.removeGlyphMarginWidget(widget);
    }
    this.glyphWidgets = visible.map(({ badge, rel }, index) => {
      const widget = this.createGutterWidget(monaco, rel, index, badge);
      editor.addGlyphMarginWidget(widget);
      return widget;
    });
  }

  /** Grows the editor with its content, up to the element's maximum height; beyond it the editor scrolls. */
  private fitHeight() {
    const element = this.host().nativeElement;
    element.style.height = `${this.editor!.getContentHeight()}px`;
  }

  private createGutterWidget(
    monaco: Monaco,
    relLine: number,
    index: number,
    badge: CodeGutterBadge,
  ): editor.IGlyphMarginWidget {
    const slot = document.createElement('div');
    slot.className = 'code-viewer-gutter-slot';

    const inner = document.createElement('div');
    inner.className = 'code-viewer-gutter-inner';

    const pill = document.createElement('span');
    pill.className = 'code-viewer-gutter-badge';
    if (badge.active) pill.classList.add('code-viewer-gutter-badge-active');
    else if (badge.overLimit) pill.classList.add('code-viewer-gutter-badge-over');
    pill.textContent = badge.text;
    if (badge.tooltip) {
      pill.title = badge.tooltip;
      pill.setAttribute('aria-label', badge.tooltip);
    }

    inner.appendChild(pill);
    slot.appendChild(inner);

    return {
      getId: () => `code-viewer-gutter-${relLine}-${index}`,
      getDomNode: () => slot,
      getPosition: () => ({
        lane: monaco.editor.GlyphMarginLane.Center,
        zIndex: 1,
        range: new monaco.Range(relLine, 1, relLine, 1),
      }),
    };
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
