import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SIDEBAR_MENU, SidebarService } from '../../../../services/sidebar.service';
import { settingsMenu } from '../../settings.routes';
import { SettingsLayoutComponent } from './settings-layout.component';

@Component({ template: '<p>section page</p>' })
class SectionPage {}

describe('SettingsLayoutComponent', () => {
  async function render(url: string): Promise<HTMLElement> {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          {
            path: 'settings',
            component: SettingsLayoutComponent,
            data: { [SIDEBAR_MENU]: settingsMenu },
            children: [
              { path: 'projects', component: SectionPage },
              { path: 'users', component: SectionPage },
              { path: 'rules', component: SectionPage },
              { path: 'quality-gate', component: SectionPage },
              { path: 'server', component: SectionPage },
            ],
          },
        ]),
      ],
    });
    const harness = await RouterTestingHarness.create(url);
    return harness.routeNativeElement!;
  }

  it('shows the heading, and the route declares a menu of the sections', async () => {
    const element = await render('/settings/users');

    expect(element.querySelector('h1')?.textContent).toContain('Settings');
    expect(element.querySelector('nav')).toBeNull();
    const menu = TestBed.inject(SidebarService).menu()!;
    expect(menu.scope).toBe('/settings');
    expect(menu.title).toBe('Settings');
    expect(menu.items.map((i) => [i.label, i.link])).toEqual([
      ['Projects', ['/settings/projects']],
      ['Users', ['/settings/users']],
      ['Sign-in', ['/settings/sign-in']],
      ['Rules', ['/settings/rules']],
      ['Quality gate', ['/settings/quality-gate']],
      ['Server', ['/settings/server']],
      ['Tasks', ['/settings/tasks']],
    ]);
  });
});
