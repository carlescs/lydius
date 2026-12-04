import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { apiErrorMessage } from '../../../../services/api.service';
import { ServerSettingsService } from '../../services/server-settings.service';

/** `/settings/server`: server-wide switches, for now the MCP endpoint (ADR 0031). */
@Component({
  selector: 'app-server-settings-page',
  imports: [RouterLink],
  templateUrl: './server-settings-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ServerSettingsPageComponent {
  private readonly service = inject(ServerSettingsService);

  protected readonly settings = this.service.settings();
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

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
}
