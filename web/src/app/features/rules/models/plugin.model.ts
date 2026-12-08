/** A rule plugin the server read from its plugins folder (ADR 0040). */
export interface PluginSummary {
  readonly id: string;
  readonly name: string;
  readonly description: string;
  readonly version: string | null;
  readonly path: string;
  readonly ruleCount: number;
}

/** A plugin the server left out, and why. */
export interface PluginProblem {
  readonly path: string;
  readonly message: string;
}

/** `GET /api/admin/plugins` and `POST /api/admin/plugins/reload`. */
export interface PluginList {
  readonly pluginsPath: string;
  readonly plugins: readonly PluginSummary[];
  readonly problems: readonly PluginProblem[];
}
