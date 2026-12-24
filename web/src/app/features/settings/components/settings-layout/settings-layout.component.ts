import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/**
 * `/settings`: holds the section's page, which has its own heading. The sections are a menu in the
 * sidebar, declared by the route (`settingsMenu`; ADR 0046).
 */
@Component({
  selector: 'app-settings-layout',
  imports: [RouterOutlet],
  templateUrl: './settings-layout.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsLayoutComponent {}
