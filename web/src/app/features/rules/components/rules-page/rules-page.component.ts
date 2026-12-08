import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { apiErrorMessage } from '../../../../services/api.service';
import { groupRules, RuleParameterDefinition } from '../../models/rule.model';
import { RulesService } from '../../services/rules.service';

/**
 * `/settings/rules`: the rule plugins the server loaded (with the ones it left out, and a reload), and every
 * rule they bring, by plugin, with the parameters projects may set (ADR 0040).
 */
@Component({
  selector: 'app-rules-page',
  imports: [SeverityBadgeComponent],
  templateUrl: './rules-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RulesPageComponent {
  private readonly service = inject(RulesService);

  protected readonly rules = this.service.rules();
  protected readonly plugins = this.service.plugins();
  protected readonly groups = computed(() => groupRules(this.rules.value()));

  protected readonly reloading = signal(false);
  protected readonly reloadError = signal<string | null>(null);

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
    const range =
      parameter.minimum !== null && parameter.maximum !== null
        ? ` (${parameter.minimum} to ${parameter.maximum})`
        : parameter.options
          ? ` (${parameter.options.join(', ')})`
          : '';
    const fallback = parameter.default === null ? '' : `: ${String(parameter.default)}`;
    return `${parameter.label}${fallback}${range}`;
  }
}
