import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { apiErrorMessage } from '../../../../services/api.service';
import {
  DEFAULT_BRANCH_WINDOW_DAYS,
  MAX_BRANCH_WINDOW_DAYS,
  MIN_BRANCH_WINDOW_DAYS,
} from '../../../projects/models/project.model';
import { ServerSettingsService } from '../../services/server-settings.service';

/** `/settings/server`: server-wide switches and defaults. */
@Component({
  selector: 'app-server-settings-page',
  imports: [RouterLink],
  templateUrl: './server-settings-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ServerSettingsPageComponent {
  private readonly service = inject(ServerSettingsService);

  protected readonly minWindowDays = MIN_BRANCH_WINDOW_DAYS;
  protected readonly maxWindowDays = MAX_BRANCH_WINDOW_DAYS;

  protected readonly settings = this.service.settings();
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

  protected readonly windowDaysInput = signal(String(DEFAULT_BRANCH_WINDOW_DAYS));
  protected readonly windowSaving = signal(false);
  protected readonly windowError = signal<string | null>(null);
  protected readonly windowNotice = signal<string | null>(null);
  protected readonly windowDaysUnchanged = computed(() => {
    const current = this.settings.value();
    return !!current && this.windowDaysInput().trim() === String(current.activeBranchWindowDays);
  });

  constructor() {
    effect(() => {
      const current = this.settings.value();
      if (current) {
        this.windowDaysInput.set(String(current.activeBranchWindowDays));
      }
    });
  }

  protected async setMcp(input: HTMLInputElement): Promise<void> {
    this.saving.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      const saved = await this.service.update({ mcpEnabled: input.checked });
      this.settings.set(saved);
      this.notice.set(
        saved.mcpEnabled
          ? 'MCP is on. Users can make access tokens on their account page.'
          : 'MCP is off. Existing access tokens stop working until it is turned on again.',
      );
    } catch (error) {
      input.checked = !input.checked;
      this.error.set(apiErrorMessage(error, 'Could not save the setting.'));
    } finally {
      this.saving.set(false);
    }
  }

  protected async saveBranchWindow(event: Event): Promise<void> {
    event.preventDefault();
    const raw = this.windowDaysInput().trim();
    const parsed = Number(raw);
    if (
      raw.length === 0 ||
      !Number.isInteger(parsed) ||
      parsed < MIN_BRANCH_WINDOW_DAYS ||
      parsed > MAX_BRANCH_WINDOW_DAYS
    ) {
      this.windowError.set(
        `Enter a whole number between ${MIN_BRANCH_WINDOW_DAYS} and ${MAX_BRANCH_WINDOW_DAYS} (0 shows all).`,
      );
      this.windowNotice.set(null);
      return;
    }

    this.windowSaving.set(true);
    this.windowError.set(null);
    this.windowNotice.set(null);
    try {
      const saved = await this.service.update({ activeBranchWindowDays: parsed });
      this.settings.set(saved);
      this.windowNotice.set(
        saved.activeBranchWindowDays === 0
          ? 'Saved. Projects show all branches and merge requests by default.'
          : `Saved. Projects show branches and merge requests analyzed in the last ${saved.activeBranchWindowDays} day(s) by default.`,
      );
    } catch (error) {
      this.windowError.set(apiErrorMessage(error, 'Could not save the setting.'));
    } finally {
      this.windowSaving.set(false);
    }
  }
}
