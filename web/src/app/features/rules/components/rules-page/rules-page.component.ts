import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ListToolbarComponent } from '../../../../components/list-toolbar/list-toolbar.component';
import { ActiveFilter } from '../../../../components/list-toolbar/list-toolbar.model';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { SEVERITIES, Severity } from '../../../../models/analysis.model';
import { apiErrorMessage } from '../../../../services/api.service';
import {
  defaultState,
  groupRules,
  RULE_STATES,
  RuleParameterDefinition,
  RuleState,
} from '../../models/rule.model';
import { RuleDefaultsEditor } from '../../services/rule-defaults-editor.service';
import { RulesService } from '../../services/rules.service';
import { SeveritySelectComponent } from '../severity-select/severity-select.component';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { IconComponent } from '../../../../components/icon/icon.component';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';

/** Remember, on this browser, whether the plugins list and the defaults card are collapsed. */
const PLUGINS_COLLAPSED_KEY = 'lydius.rules.pluginsCollapsed';
const DEFAULTS_COLLAPSED_KEY = 'lydius.rules.defaultsCollapsed';

/**
 * `/settings/rules`: the rule plugins the server loaded (with the ones it left out, and a reload), and every
 * rule they bring, by plugin, with the parameters projects may set (ADR 0040). Admins turn rules on or off and
 * change their severity for every project here, and roll both back to the rule's own (ADR 0048, 0069).
 * `?q=…&status=Disabled&severity=High&changed=true` searches the rules (name, id, description, group), shows those
 * with one state or of one severity, or only those with a severity changed (ADR 0058).
 */
@Component({
  selector: 'app-rules-page',
  imports: [
    PageHeaderComponent,
    RouterLink,
    SkeletonComponent,
    LoadErrorComponent,
    IconComponent,
    ListToolbarComponent,
    SeverityBadgeComponent,
    SeveritySelectComponent,
  ],
  providers: [RuleDefaultsEditor],
  templateUrl: './rules-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RulesPageComponent {
  private readonly service = inject(RulesService);
  /** The server-wide rule states and severity overrides, as edited. */
  protected readonly editor = inject(RuleDefaultsEditor);
  private readonly router = inject(Router);

  /** Query parameters. */
  readonly q = input<string, unknown>('', {
    transform: (v) => (typeof v === 'string' ? v : ''),
  });
  readonly severity = input(undefined, {
    transform: (v: unknown): Severity | undefined => SEVERITIES.find((s) => s === v),
  });
  readonly changed = input(false, { transform: booleanAttribute });
  readonly status = input(undefined, {
    transform: (v: unknown): RuleState | undefined => RULE_STATES.find((s) => s === v),
  });

  protected readonly severities = SEVERITIES;
  protected readonly ruleStates = RULE_STATES;
  protected readonly defaultState = defaultState;
  protected readonly rules = this.service.rules();
  protected readonly plugins = this.service.plugins();

  /** The rules that match the search and filters; a severity means the one a rule has now. */
  protected readonly visibleRules = computed(() => {
    const search = this.q().trim().toLowerCase();
    const severity = this.severity();
    const changed = this.changed();
    const status = this.status();
    return this.rules.value().filter((rule) => {
      const current = this.editor.overrideOf(rule) ?? rule.severity;
      return (
        (!status || this.editor.stateOf(rule) === status) &&
        (!severity || current === severity) &&
        (!changed || rule.id in this.editor.overrides()) &&
        (!search ||
          `${rule.name} ${rule.id} ${rule.description} ${rule.group ?? ''}`
            .toLowerCase()
            .includes(search))
      );
    });
  });
  protected readonly groups = computed(() => groupRules(this.visibleRules()));

  protected readonly activeFilters = computed<readonly ActiveFilter[]>(() => [
    ...(this.q().trim() ? [{ key: 'q', label: `“${this.q().trim()}”` }] : []),
    ...(this.status() ? [{ key: 'status', label: this.status()! }] : []),
    ...(this.severity() ? [{ key: 'severity', label: this.severity()! }] : []),
    ...(this.changed() ? [{ key: 'changed', label: 'Severity changed' }] : []),
  ]);
  protected readonly summary = computed(() => {
    const total = this.rules.value().length;
    const shown = this.visibleRules().length;
    const noun = total === 1 ? 'rule' : 'rules';
    return this.activeFilters().length > 0 ? `${shown} of ${total} ${noun}` : `${total} ${noun}`;
  });

  /** How many of the listed rules are turned on or off against their default. */
  protected readonly stateCount = computed(
    () => this.rules.value().filter((rule) => rule.id in this.editor.states()).length,
  );
  /** How many of the listed rules have a severity of their own choosing. */
  protected readonly overrideCount = computed(
    () => this.rules.value().filter((rule) => rule.id in this.editor.overrides()).length,
  );
  /** Whether the plugins list is shown; plugins left out stay shown either way. */
  protected readonly pluginsOpen = signal(!readCollapsed(PLUGINS_COLLAPSED_KEY));
  /** Whether the defaults card shows its explanation and reset; saving stays reachable either way. */
  protected readonly defaultsOpen = signal(!readCollapsed(DEFAULTS_COLLAPSED_KEY));
  protected readonly reloading = signal(false);
  protected readonly reloadError = signal<string | null>(null);

  protected setParam(name: 'q' | 'status' | 'severity' | 'changed', value: string | boolean): void {
    void this.router.navigate([], {
      queryParams: { [name]: value || null },
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilters(): void {
    void this.router.navigate([], {
      queryParams: { q: null, status: null, severity: null, changed: null },
      queryParamsHandling: 'merge',
    });
  }

  /** Every listed rule back to its own state and severity (saved with the button next to it). */
  protected resetAll(): void {
    this.editor.reset(new Set(this.rules.value().map((rule) => rule.id)));
  }

  protected togglePlugins(): void {
    this.pluginsOpen.update((open) => !open);
    writeCollapsed(PLUGINS_COLLAPSED_KEY, !this.pluginsOpen());
  }

  protected toggleDefaults(): void {
    this.defaultsOpen.update((open) => !open);
    writeCollapsed(DEFAULTS_COLLAPSED_KEY, !this.defaultsOpen());
  }

  /** Reads the server's plugins folder again, then the rules. */
  protected async reload(): Promise<void> {
    this.reloading.set(true);
    this.reloadError.set(null);
    try {
      const list = await this.service.reloadPlugins();
      this.plugins.set(list);
      this.rules.reload();
    } catch (error) {
      this.reloadError.set(apiErrorMessage(error, 'The plugins could not be reloaded.'));
    } finally {
      this.reloading.set(false);
    }
  }

  /** "Maximum complexity: 15 (1 to 1000)". */
  protected describe(parameter: RuleParameterDefinition): string {
    let range = '';
    if (parameter.minimum !== null && parameter.maximum !== null) {
      range = ` (${parameter.minimum} to ${parameter.maximum})`;
    } else if (parameter.options) {
      range = ` (${parameter.options.join(', ')})`;
    }
    const fallback = parameter.default === null ? '' : `: ${String(parameter.default)}`;
    return `${parameter.label}${fallback}${range}`;
  }
}

/** Whether a card is collapsed on this browser; cards start collapsed until opened. */
function readCollapsed(key: string): boolean {
  try {
    return localStorage.getItem(key) !== 'false';
  } catch {
    return true; // storage blocked
  }
}

function writeCollapsed(key: string, value: boolean): void {
  try {
    localStorage.setItem(key, String(value));
  } catch {
    // storage blocked: the choice lasts until the page is reloaded
  }
}
