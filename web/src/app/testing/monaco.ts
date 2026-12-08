import { Provider } from '@angular/core';
import { Monaco, MonacoLoaderService } from '../services/monaco-loader.service';

/** A glyph margin widget registered on a {@link FakeEditor}. */
export interface FakeGlyphWidget {
  id: string;
  domNode: HTMLElement;
  position: { lane: number; zIndex: number; range: FakeRange };
}

/** What a spec can check about the editor the code viewer created. */
export interface FakeEditor {
  value: string;
  language: string;
  options: Record<string, unknown>;
  decorations: { range: FakeRange; options: Record<string, unknown> }[];
  glyphWidgets: FakeGlyphWidget[];
  revealedLines: number[];
  theme: string;
  disposed: boolean;
}

/** What a spec can check about the diff editor the code diff created: each side is a {@link FakeEditor}. */
export interface FakeDiffEditor {
  original: FakeEditor;
  modified: FakeEditor;
  options: Record<string, unknown>;
  disposed: boolean;
}

class FakeRange {
  constructor(
    readonly startLineNumber: number,
    readonly startColumn: number,
    readonly endLineNumber: number,
    readonly endColumn: number,
  ) {}
}

interface GlyphWidgetLike {
  getId(): string;
  getDomNode(): HTMLElement;
  getPosition(): FakeGlyphWidget['position'];
}

/**
 * Monaco does not run in jsdom: specs provide this instead of {@link MonacoLoaderService}. It
 * records what the code viewer asked of the editor in `editors`, and what the code diff asked of the
 * diff editor in `diffEditors`. Pass `fail` to test the fallback.
 */
export function provideFakeMonaco(options: { fail?: boolean } = {}): {
  providers: Provider[];
  editors: FakeEditor[];
  diffEditors: FakeDiffEditor[];
} {
  const editors: FakeEditor[] = [];
  const diffEditors: FakeDiffEditor[] = [];
  let theme = '';

  /** An editor on `model`, recording into `state`. */
  function fakeEditor(model: { value: string; language: string }, state: FakeEditor) {
    return {
      getModel: () => ({
        setValue: (value: string) => (model.value = value),
        getLineCount: () => model.value.split('\n').length,
        getLineMaxColumn: (lineNumber: number) =>
          (model.value.split('\n')[lineNumber - 1]?.length ?? 0) + 1,
        dispose: () => undefined,
        get language() {
          return model.language;
        },
        set language(value: string) {
          model.language = value;
        },
      }),
      updateOptions: (changes: Record<string, unknown>) => Object.assign(state.options, changes),
      createDecorationsCollection: () => ({
        set: (decorations: FakeEditor['decorations']) => (state.decorations = decorations),
        clear: () => (state.decorations = []),
      }),
      addGlyphMarginWidget: (widget: GlyphWidgetLike) => {
        state.glyphWidgets.push({
          id: widget.getId(),
          domNode: widget.getDomNode(),
          position: widget.getPosition(),
        });
      },
      removeGlyphMarginWidget: (widget: GlyphWidgetLike) => {
        const id = widget.getId();
        state.glyphWidgets = state.glyphWidgets.filter((w) => w.id !== id);
      },
      onDidContentSizeChange: () => undefined,
      getContentHeight: () => 100,
      revealLinesInCenterIfOutsideViewport: () => undefined,
      revealLineInCenter: (lineNumber: number) => state.revealedLines.push(lineNumber),
      dispose: () => (state.disposed = true),
    };
  }

  function editorState(
    model: { value: string; language: string },
    editorOptions: Record<string, unknown>,
  ): FakeEditor {
    return {
      get value() {
        return model.value;
      },
      get language() {
        return model.language;
      },
      options: { ...editorOptions },
      decorations: [],
      glyphWidgets: [],
      revealedLines: [],
      theme,
      disposed: false,
    };
  }

  const monaco = {
    Range: FakeRange,
    languages: {
      getLanguages: () => [
        { id: 'csharp', extensions: ['.cs', '.csx'] },
        { id: 'dockerfile', extensions: ['.dockerfile'], filenames: ['Dockerfile'] },
        { id: 'json', extensions: ['.json'] },
      ],
    },
    editor: {
      GlyphMarginLane: { Left: 1, Center: 2, Right: 3 },
      setTheme: (name: string) => {
        theme = name;
        editors.forEach((e) => (e.theme = name));
        diffEditors.forEach((d) => (d.original.theme = d.modified.theme = name));
      },
      createModel: (value: string, language: string) => ({ value, language }),
      setModelLanguage: (model: { language: string }, language: string) =>
        (model.language = language),
      create: (_element: HTMLElement, createOptions: Record<string, unknown>) => {
        const model = createOptions['model'] as { value: string; language: string };
        const state = editorState(model, createOptions);
        editors.push(state);
        return fakeEditor(model, state);
      },
      createDiffEditor: (_element: HTMLElement, createOptions: Record<string, unknown>) => {
        type Model = { value: string; language: string; setValue?: unknown; dispose?: unknown };
        let sides: { original: Model; modified: Model } | null = null;
        let diff: FakeDiffEditor | null = null;
        let originalEditor: ReturnType<typeof fakeEditor> | null = null;
        let modifiedEditor: ReturnType<typeof fakeEditor> | null = null;
        return {
          setModel: (models: { original: Model; modified: Model }) => {
            for (const model of [models.original, models.modified]) {
              model.setValue = (value: string) => (model.value = value);
              model.dispose = () => undefined;
            }
            sides = models;
            diff = {
              original: editorState(models.original, {}),
              modified: editorState(models.modified, {}),
              options: { ...createOptions },
              disposed: false,
            };
            diffEditors.push(diff);
            originalEditor = fakeEditor(models.original, diff.original);
            modifiedEditor = fakeEditor(models.modified, diff.modified);
          },
          getModel: () => sides,
          getOriginalEditor: () => originalEditor,
          getModifiedEditor: () => modifiedEditor,
          onDidUpdateDiff: () => undefined,
          dispose: () => diff && (diff.disposed = true),
        };
      },
    },
  } as unknown as Monaco;

  const loader: Pick<MonacoLoaderService, 'load'> = {
    load: () => (options.fail ? Promise.reject(new Error('offline')) : Promise.resolve(monaco)),
  };
  return { providers: [{ provide: MonacoLoaderService, useValue: loader }], editors, diffEditors };
}
