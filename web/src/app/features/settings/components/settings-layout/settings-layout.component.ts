import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { IconComponent, IconName } from '../../../../components/icon/icon.component';

interface SettingsSection {
  readonly label: string;
  readonly path: string;
  readonly icon: IconName;
}

/** `/settings`: the settings heading and its sections (projects, users, rules, quality gate, server) as tabs above the page. */
@Component({
  selector: 'app-settings-layout',
  imports: [RouterLink, RouterLinkActive, RouterOutlet, IconComponent],
  templateUrl: './settings-layout.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsLayoutComponent {
  protected readonly sections: readonly SettingsSection[] = [
    { label: 'Projects', path: '/settings/projects', icon: 'folder' },
    { label: 'Users', path: '/settings/users', icon: 'users' },
    { label: 'Rules', path: '/settings/rules', icon: 'shield' },
    { label: 'Quality gate', path: '/settings/quality-gate', icon: 'check-circle' },
    { label: 'Server', path: '/settings/server', icon: 'settings' },
  ];
}
