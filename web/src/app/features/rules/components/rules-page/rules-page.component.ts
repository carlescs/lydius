import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { groupRules } from '../../models/rule.model';
import { RulesService } from '../../services/rules.service';

/** `/settings/rules`: every rule a scan runs, by kind. Projects turn rules off in their settings. */
@Component({
  selector: 'app-rules-page',
  imports: [SeverityBadgeComponent],
  templateUrl: './rules-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RulesPageComponent {
  protected readonly rules = inject(RulesService).rules();
  protected readonly groups = computed(() => groupRules(this.rules.value()));
}
