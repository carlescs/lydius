import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { IconComponent } from '../../../../components/icon/icon.component';
import { apiErrorMessage } from '../../../../services/api.service';
import { AuthService } from '../../../../services/auth.service';
import { DialogService } from '../../../../services/dialog.service';
import {
  ACCESS_TOKEN_LIFETIMES,
  AccessToken,
  CreatedAccessToken,
  MAX_ACCESS_TOKEN_NAME_LENGTH,
} from '../../models/access-token.model';
import { AccessTokensService } from '../../services/access-tokens.service';
import { ToastService } from '../../../../services/toast.service';
import { WhenPipe } from '../../../../pipes/when.pipe';

/**
 * The signed-in user's personal access tokens on the account page: they connect an assistant such as Claude to the
 * MCP endpoint, which reads projects and their issues (ADR 0031). Shown only once an admin turned MCP on.
 */
@Component({
  selector: 'app-access-tokens-card',
  imports: [WhenPipe, DatePipe, ReactiveFormsModule, RouterLink, IconComponent],
  templateUrl: './access-tokens-card.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccessTokensCardComponent {
  private readonly toasts = inject(ToastService);
  private readonly service = inject(AccessTokensService);
  private readonly dialogs = inject(DialogService);

  protected readonly isAdmin = inject(AuthService).isAdmin;
  protected readonly tokens = this.service.tokens();
  protected readonly lifetimes = ACCESS_TOKEN_LIFETIMES;
  protected readonly maxNameLength = MAX_ACCESS_TOKEN_NAME_LENGTH;
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly copied = signal(false);
  /** The token just made, shown until the user is done with it: the server does not keep it. */
  protected readonly created = signal<CreatedAccessToken | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', Validators.maxLength(MAX_ACCESS_TOKEN_NAME_LENGTH)],
    lifetime: ['90'],
  });

  /** The command that adds Lydius to Claude Code with the new token. */
  protected readonly claudeCommand = computed(() => {
    const created = this.created();
    const url = this.tokens.value()?.mcpUrl;
    return created && url
      ? `claude mcp add --transport http lydius ${url} --header "Authorization: Bearer ${created.value}"`
      : '';
  });

  protected async create(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.start();
    const { name, lifetime } = this.form.getRawValue();
    try {
      const created = await this.service.create(
        name.trim(),
        lifetime === 'never' ? null : Number(lifetime),
      );
      this.form.reset();
      this.created.set(created);
      this.tokens.reload();
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not make the token.'));
    } finally {
      this.busy.set(false);
    }
  }

  protected async copy(text: string): Promise<void> {
    try {
      await navigator.clipboard.writeText(text);
      this.copied.set(true);
    } catch {
      // No clipboard access (e.g. plain HTTP): the text stays selectable in the field.
    }
  }

  protected done(): void {
    this.created.set(null);
    this.copied.set(false);
  }

  protected async revoke(token: AccessToken): Promise<void> {
    const confirmed = await this.dialogs.confirm({
      title: 'Revoke token',
      message: `Assistants using “${token.name}” lose access to Lydius at once.`,
      confirmLabel: 'Revoke token',
      danger: true,
    });
    if (!confirmed) {
      return;
    }
    this.start();
    try {
      await this.service.revoke(token.id);
      if (this.created()?.token.id === token.id) {
        this.done();
      }
      this.toasts.show(`Token “${token.name}” revoked.`);
      this.tokens.reload();
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not revoke the token.'));
    } finally {
      this.busy.set(false);
    }
  }

  private start(): void {
    this.busy.set(true);
    this.error.set(null);
  }
}
