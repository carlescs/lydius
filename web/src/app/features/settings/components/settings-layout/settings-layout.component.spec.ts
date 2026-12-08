import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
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

  it('links to each section and marks the current one', async () => {
    const element = await render('/settings/users');
    const links = [...element.querySelectorAll('nav[aria-label="Settings"] a')];

    expect(element.querySelector('h1')?.textContent).toContain('Settings');
    expect(links.map((a) => a.getAttribute('href'))).toEqual([
      '/settings/projects',
      '/settings/users',
      '/settings/rules',
      '/settings/quality-gate',
      '/settings/server',
    ]);
    expect(links.map((a) => a.getAttribute('aria-current'))).toEqual([
      null,
      'page',
      null,
      null,
      null,
    ]);
  });
});
