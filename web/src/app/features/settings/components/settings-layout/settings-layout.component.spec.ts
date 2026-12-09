import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SidebarService } from '../../../../services/sidebar.service';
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

  it('gives the sidebar a menu of the sections', async () => {
    const element = await render('/settings/users');

    expect(element.querySelector('h1')?.textContent).toContain('Settings');
    expect(element.querySelector('nav')).toBeNull();
    const menu = TestBed.inject(SidebarService).menu()!;
    expect(menu.scope).toBe('/settings');
    expect(menu.title).toBe('Settings');
    expect(menu.items.map((i) => [i.label, i.link])).toEqual([
      ['Projects', ['/settings/projects']],
      ['Users', ['/settings/users']],
      ['Rules', ['/settings/rules']],
      ['Quality gate', ['/settings/quality-gate']],
      ['Server', ['/settings/server']],
    ]);
  });
});
