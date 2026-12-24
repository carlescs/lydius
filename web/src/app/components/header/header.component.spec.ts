import { BreakpointObserver, BreakpointState } from '@angular/cdk/layout';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { JumpService } from '../../services/jump.service';
import { LiveUpdatesService } from '../../services/live-updates.service';
import { SidebarService } from '../../services/sidebar.service';
import { currentUser } from '../../testing/fixtures';
import { loadSession } from '../../testing/session';
import { HeaderComponent, initialsOf } from './header.component';

@Component({ template: '' })
class BlankPage {}

describe('HeaderComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<HeaderComponent>;
  let element: HTMLElement;
  const live = { settled: signal(false), connected: signal(false), reconnect: vi.fn() };

  async function render(desktop: boolean, displayName: string | null = 'Ada'): Promise<void> {
    TestBed.configureTestingModule({
      imports: [HeaderComponent],
      providers: [
        provideRouter([{ path: '**', component: BlankPage }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: LiveUpdatesService, useValue: live },
        {
          provide: BreakpointObserver,
          useValue: {
            observe: () => of<BreakpointState>({ matches: desktop, breakpoints: {} }),
          },
        },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    await loadSession(http, currentUser({ displayName }));
    fixture = TestBed.createComponent(HeaderComponent);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  }

  const button = (text: string) =>
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
  const menuButton = () =>
    element.querySelector<HTMLButtonElement>('[aria-label="Open navigation"]')!;
  const userMenuTrigger = () =>
    element.querySelector<HTMLButtonElement>('button[aria-haspopup="menu"]')!;
  const userMenu = () => document.querySelector<HTMLElement>('[role="menu"]');

  beforeEach(() => {
    live.settled.set(false);
    live.connected.set(false);
    live.reconnect.mockClear();
  });

  afterEach(() => {
    fixture?.destroy();
    http.verify();
  });

  it('opens the search', async () => {
    await render(true);
    const open = vi.spyOn(TestBed.inject(JumpService), 'open').mockResolvedValue();
    button('Search or jump to').click();
    expect(open).toHaveBeenCalledWith();
  });

  it('shows the signed-in user as a badge with initials', async () => {
    await render(true);
    expect(userMenuTrigger().textContent?.trim()).toBe('A');
    expect(userMenuTrigger().getAttribute('aria-label')).toBe('User menu for Ada');
    expect(userMenuTrigger().title).toBe('Ada');
    expect(userMenuTrigger().getAttribute('aria-expanded')).toBe('false');
    expect(button('Sign out')).toBeUndefined();
    expect(userMenu()).toBeNull();
  });

  it('opens a user menu with an entry for the account page', async () => {
    await render(true);

    userMenuTrigger().click();
    fixture.detectChanges();

    const menu = userMenu()!;
    expect(menu).toBeTruthy();
    expect(menu.textContent).toContain('Ada');
    expect(userMenuTrigger().getAttribute('aria-expanded')).toBe('true');
    const accountItem = menu.querySelector<HTMLAnchorElement>('a[role="menuitem"]')!;
    expect(accountItem.textContent?.trim()).toBe('Account');
    expect(accountItem.getAttribute('href')).toBe('/account');

    accountItem.click();
    fixture.detectChanges();
    expect(userMenu()).toBeNull();
  });

  it('closes the user menu on Escape and on navigation', async () => {
    await render(true);

    userMenuTrigger().click();
    fixture.detectChanges();
    expect(userMenu()).toBeTruthy();

    userMenu()!.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();
    expect(userMenu()).toBeNull();

    userMenuTrigger().click();
    fixture.detectChanges();
    expect(userMenu()).toBeTruthy();

    await TestBed.inject(Router).navigateByUrl('/projects');
    fixture.detectChanges();
    expect(userMenu()).toBeNull();
  });

  it('builds the badge from the user name when there is no display name', async () => {
    await render(true, null);
    expect(userMenuTrigger().textContent?.trim()).toBe(initialsOf(userMenuTrigger().title));
    expect(userMenuTrigger().textContent?.trim()).not.toBe('');
  });

  it('takes initials from the first and last words of a name', () => {
    expect(initialsOf('Ada Lovelace')).toBe('AL');
    expect(initialsOf('Ada King Lovelace')).toBe('AL');
    expect(initialsOf('ada')).toBe('A');
    expect(initialsOf('grace.hopper')).toBe('GH');
    expect(initialsOf('  ')).toBe('?');
  });

  it('signs out from the user menu and ends on the sign-in page', async () => {
    await render(true);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    userMenuTrigger().click();
    await fixture.whenStable();
    const signOut = [
      ...userMenu()!.querySelectorAll<HTMLButtonElement>('button[role="menuitem"]'),
    ].find((b) => b.textContent?.includes('Sign out'))!;
    signOut.click();
    http.expectOne('/api/auth/sign-out').flush(null);
    await new Promise((resolve) => setTimeout(resolve));

    expect(navigate).toHaveBeenCalledWith('/sign-in');
  });

  it('toggles the mobile navigation drawer from the menu button', async () => {
    await render(false);
    const sidebar = TestBed.inject(SidebarService);

    expect(menuButton().getAttribute('aria-expanded')).toBe('false');
    menuButton().click();
    await fixture.whenStable();

    expect(sidebar.drawerOpen()).toBe(true);
    expect(menuButton().getAttribute('aria-expanded')).toBe('true');
  });

  it('warns when live updates are lost, and a click reconnects', async () => {
    await render(true);
    expect(button('Reconnecting')).toBeUndefined();

    live.settled.set(true);
    fixture.detectChanges();
    expect(button('Reconnecting')).toBeTruthy();
    button('Reconnecting').click();
    expect(live.reconnect).toHaveBeenCalledOnce();

    live.connected.set(true);
    fixture.detectChanges();
    expect(button('Reconnecting')).toBeUndefined();
  });
});
