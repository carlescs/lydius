import { Provider } from '@angular/core';
import { Monaco, MonacoLoaderService } from '../services/monaco-loader.service';

/** What a spec can check about the editor the code viewer created. */
export interface FakeEditor {
  value: string;
  language: string;
  options: Record<string, unknown>;
  decorations: { range: FakeRange; options: Record<string, unknown> }[];
  revealedLines: number[];
  theme: string;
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

/**
 * Monaco does not run in jsdom: specs provide this instead of {@link MonacoLoaderService}. It
 * records what the code viewer asked of the editor in `editors`. Pass `fail` to test the fallback.
 */
export function provideFakeMonaco(options: { fail?: boolean } = {}): {
  providers: Provider[];
  editors: FakeEditor[];
} {
  const editors: FakeEditor[] = [];
  let theme = '';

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
      setTheme: (name: string) => {
        theme = name;
        editors.forEach((e) => (e.theme = name));
      },
      createModel: (value: string, language: string) => ({ value, language }),
      setModelLanguage: (model: { language: string }, language: string) =>
        (model.language = language),
      create: (_element: HTMLElement, createOptions: Record<string, unknown>) => {
        const model = createOptions['model'] as { value: string; language: string };
        const state: FakeEditor = {
          get value() {
            return model.value;
          },
          get language() {
            return model.language;
          },
          options: { ...createOptions },
          decorations: [],
          revealedLines: [],
          theme,
          disposed: false,
        };
        editors.push(state);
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
          updateOptions: (changes: Record<string, unknown>) =>
            Object.assign(state.options, changes),
          createDecorationsCollection: () => ({
            set: (decorations: FakeEditor['decorations']) => (state.decorations = decorations),
            clear: () => (state.decorations = []),
          }),
          onDidContentSizeChange: () => undefined,
          getContentHeight: () => 100,
          revealLinesInCenterIfOutsideViewport: () => undefined,
          revealLineInCenter: (lineNumber: number) => state.revealedLines.push(lineNumber),
          dispose: () => (state.disposed = true),
        };
      },
    },
  } as unknown as Monaco;

  const loader: Pick<MonacoLoaderService, 'load'> = {
    load: () => (options.fail ? Promise.reject(new Error('offline')) : Promise.resolve(monaco)),
  };
  return { providers: [{ provide: MonacoLoaderService, useValue: loader }], editors };
}
