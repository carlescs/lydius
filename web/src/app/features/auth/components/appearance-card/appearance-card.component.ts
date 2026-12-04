import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { IconComponent } from '../../../../components/icon/icon.component';
import { Theme, THEMES } from '../../../../models/theme.model';
import { apiErrorMessage } from '../../../../services/api.service';
import { ThemeService } from '../../../../services/theme.service';

/** The signed-in user's colour theme: the device's scheme, light or dark (ADR 0027). */
@Component({
  selector: 'app-appearance-card',
  imports: [IconComponent],
  templateUrl: './appearance-card.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppearanceCardComponent {
  private readonly themes = inject(ThemeService);

  protected readonly options = THEMES;
  protected readonly theme = this.themes.theme;
  protected readonly error = signal<string | null>(null);

  protected async choose(theme: Theme): Promise<void> {
    if (theme === this.theme()) return;
    this.error.set(null);
    try {
      await this.themes.set(theme);
    } catch (error) {
      this.error.set(apiErrorMessage(error, 'Could not save the theme.'));
    }
  }
}
