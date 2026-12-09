import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { IsActiveMatchOptions, RouterOutlet } from '@angular/router';
import { IconName } from '../../../../components/icon/icon.component';
import { SidebarService } from '../../../../services/sidebar.service';

interface SettingsSection {
  readonly label: string;
  readonly path: string;
  readonly icon: IconName;
}

/** A section stays current on its own subpages (a project's settings) and whatever the query. */
const SECTION_ACTIVE: IsActiveMatchOptions = {
  paths: 'subset',
  queryParams: 'ignored',
  matrixParams: 'ignored',
  fragment: 'ignored',
};

/**
 * `/settings`: the settings heading above the section's page. It gives the sidebar the sections
 * (projects, users, rules, quality gate, server) as a menu in place of the main one (ADR 0046).
 */
@Component({
  selector: 'app-settings-layout',
  imports: [RouterOutlet],
  templateUrl: './settings-layout.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsLayoutComponent {
  private readonly sections: readonly SettingsSection[] = [
    { label: 'Projects', path: '/settings/projects', icon: 'folder' },
    { label: 'Users', path: '/settings/users', icon: 'users' },
    { label: 'Rules', path: '/settings/rules', icon: 'shield' },
    { label: 'Quality gate', path: '/settings/quality-gate', icon: 'check-circle' },
    { label: 'Server', path: '/settings/server', icon: 'settings' },
  ];

  constructor() {
    inject(SidebarService).setMenu({
      scope: '/settings',
      title: 'Settings',
      icon: 'settings',
      items: this.sections.map((section) => ({
        label: section.label,
        icon: section.icon,
        link: [section.path],
        activeOptions: SECTION_ACTIVE,
      })),
    });
  }
}
