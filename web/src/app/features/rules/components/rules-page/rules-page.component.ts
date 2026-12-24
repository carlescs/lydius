import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { SaveBarComponent } from '../../../../components/save-bar/save-bar.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { apiErrorMessage } from '../../../../services/api.service';
import { RuleDisclosure } from '../../models/rule-disclosure';
import { filterRules, toRuleFilter } from '../../models/rule-filter';
import {
  changedRulesText,
  defaultState,
  groupRules,
  RULE_STATES,
  RuleDefinition,
  RuleParameterDefinition,
} from '../../models/rule.model';
import { RuleDefaultsEditor } from '../../services/rule-defaults-editor.service';
import { RulesService } from '../../services/rules.service';
import { RuleFilterChange, RuleToolbarComponent } from '../rule-toolbar/rule-toolbar.component';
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
 * The rules are listed by plugin and group, closed until opened when they are many, and the filters live in the query
 * string (ADR 0085).
 */
@Component({
  selector: 'app-rules-page',
  imports: [
    PageHeaderComponent,
    RouterLink,
    SkeletonComponent,
    LoadErrorComponent,
    IconComponent,
    RuleToolbarComponent,
    SaveBarComponent,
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

  /** Query parameters, read by `toRuleFilter`. */
  readonly q = input<string | undefined>();
  readonly plugin = input<string | undefined>();
  readonly type = input<string | undefined>();
  readonly status = input<string | undefined>();
  readonly severity = input<string | undefined>();
  readonly changed = input<string | undefined>();

  protected readonly filter = computed(() =>
    toRuleFilter({
      q: this.q(),
      plugin: this.plugin(),
      type: this.type(),
      status: this.status(),
      severity: this.severity(),
      changed: this.changed(),
    }),
  );

  protected readonly ruleStates = RULE_STATES;
  protected readonly defaultState = defaultState;
  protected readonly rules = this.service.rules();
  protected readonly plugins = this.service.plugins();

  /** The rules that match the search and filters; status and severity mean the ones a rule has now. */
  protected readonly visibleRules = computed(() =>
    filterRules(this.rules.hasValue() ? this.rules.value() : [], this.filter(), {
      state: (rule) => this.editor.stateOf(rule),
      severity: (rule) => this.editor.overrideOf(rule) ?? rule.severity,
      changed: (rule) => this.editor.isChanged(rule),
    }),
  );
  protected readonly filtered = computed(() => Object.values(this.filter()).some(Boolean));
  protected readonly groups = computed(() => groupRules(this.visibleRules()));
  protected readonly disclosure = new RuleDisclosure(
    this.groups,
    computed(() => JSON.stringify(this.filter())),
  );
  protected readonly changedCount = computed(
    () => this.rules.value().filter((rule) => this.editor.isChanged(rule)).length,
  );
  protected readonly unsavedText = computed(() => changedRulesText(this.editor.unsaved()));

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
  /** Whether the defaults card shows its explanation and reset. */
  protected readonly defaultsOpen = signal(!readCollapsed(DEFAULTS_COLLAPSED_KEY));
  protected readonly reloading = signal(false);
  protected readonly reloadError = signal<string | null>(null);

  protected setFilter(queryParams: RuleFilterChange): void {
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge' });
  }

  /** "12 on, 2 changed": what a closed group holds. */
  protected describeGroup(rules: readonly RuleDefinition[]): string {
    const on = rules.filter((rule) => this.editor.stateOf(rule) === 'Enabled').length;
    const changed = rules.filter((rule) => this.editor.isChanged(rule)).length;
    return `${on} on${changed > 0 ? `, ${changed} changed` : ''}`;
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
