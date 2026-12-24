import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { DialogService } from '../services/dialog.service';
import { UnsavedChangesService } from '../services/unsaved-changes.service';
import { unsavedChangesGuard } from './unsaved-changes.guard';

@Component({ template: '' })
class BlankComponent {}

describe('unsavedChangesGuard', () => {
  const user = signal<object | null>({});
  const confirm = vi.fn<() => Promise<boolean>>();
  let router: Router;

  beforeEach(async () => {
    user.set({});
    confirm.mockReset();
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: { user } },
        { provide: DialogService, useValue: { confirm } },
        provideRouter([
          { path: 'form', component: BlankComponent, canDeactivate: [unsavedChangesGuard] },
          { path: 'other', component: BlankComponent },
        ]),
      ],
    });
    router = TestBed.inject(Router);
    await router.navigateByUrl('/form');
  });

  it('leaves without asking when nothing changed', async () => {
    await router.navigateByUrl('/other');

    expect(router.url).toBe('/other');
    expect(confirm).not.toHaveBeenCalled();
  });

  it.each([
    [false, '/form'],
    [true, '/other'],
  ])('asks when there are changes (leave: %s)', async (leave, url) => {
    TestBed.inject(UnsavedChangesService).add(() => true);
    confirm.mockResolvedValue(leave);

    await router.navigateByUrl('/other');

    expect(confirm).toHaveBeenCalledOnce();
    expect(router.url).toBe(url);
  });

  it('does not ask once the session has ended', async () => {
    TestBed.inject(UnsavedChangesService).add(() => true);
    user.set(null);

    await router.navigateByUrl('/other');

    expect(router.url).toBe('/other');
    expect(confirm).not.toHaveBeenCalled();
  });
});
