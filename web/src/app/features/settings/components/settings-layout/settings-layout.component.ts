import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/**
 * `/settings`: the settings heading above the section's page. The sections are a menu in the
 * sidebar, declared by the route (`settingsMenu`; ADR 0046).
 */
@Component({
  selector: 'app-settings-layout',
  imports: [RouterOutlet],
  templateUrl: './settings-layout.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsLayoutComponent {}
