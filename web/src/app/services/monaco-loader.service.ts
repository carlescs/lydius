import { Injectable } from '@angular/core';

/** The part of Monaco's API the dashboard uses (the editor API, without language services). */
/** The editors' theme in dark mode: vs-dark with more legible comments. */
export const DARK_THEME = 'lydius-dark';

export type Monaco = typeof import('monaco-editor/editor/editor.api');

declare global {
  interface Window {
    MonacoEnvironment?: { getWorker(workerId: string, label: string): Worker };
  }
}

/**
 * Loads the Monaco editor on first use, as a lazy chunk, so pages that show no code never download it.
 * Only the core editor and the basic (Monarch) languages are loaded: the dashboard shows code read-only,
 * so it needs syntax colouring, not language services. Specs replace this service with a fake.
 */
@Injectable({ providedIn: 'root' })
export class MonacoLoaderService {
  private monaco?: Promise<Monaco>;

  load(): Promise<Monaco> {
    return (this.monaco ??= this.import());
  }

  private async import(): Promise<Monaco> {
    // The editor worker runs diffing and word lookups off the main thread; every language uses it.
    window.MonacoEnvironment ??= {
      getWorker: () =>
        new Worker(new URL('./monaco.worker', import.meta.url), {
          type: 'module',
        }),
    };

    const [, monaco] = await Promise.all([
      this.loadStylesheet(),
      import('monaco-editor/editor/editor.api'),
      import('monaco-editor/basic-languages/monaco.contribution'),
    ]);
    // vs-dark's comment green is under 4.5:1 on highlighted lines; this one keeps AA contrast.
    monaco.editor.defineTheme(DARK_THEME, {
      base: 'vs-dark',
      inherit: true,
      rules: [{ token: 'comment', foreground: '8fbc7a' }],
      colors: {},
    });
    return monaco;
  }

  /**
   * Monaco's stylesheet is built as its own bundle (`monaco.css`, see angular.json) and linked on
   * first use: the builder drops the CSS files Monaco's modules import.
   */
  private loadStylesheet(): Promise<void> {
    return new Promise((resolve, reject) => {
      const link = document.createElement('link');
      link.rel = 'stylesheet';
      link.href = new URL('monaco.css', document.baseURI).href;
      link.onload = () => resolve();
      link.onerror = () => reject(new Error('Could not load the code editor stylesheet.'));
      document.head.appendChild(link);
    });
  }
}
