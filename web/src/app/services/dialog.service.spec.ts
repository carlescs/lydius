import { TestBed } from '@angular/core/testing';
import { clickDialogButton, hasOpenDialog, openDialog } from '../testing/dialogs';
import { DialogService } from './dialog.service';

describe('DialogService', () => {
  const options = { title: 'Delete alpha?', message: 'Gone for good.', confirmLabel: 'Delete' };

  it('resolves true when confirmed', async () => {
    const answer = TestBed.inject(DialogService).confirm({ ...options, danger: true });
    const dialog = await openDialog();

    expect(dialog.getAttribute('role')).toBe('alertdialog');
    expect(dialog.textContent).toContain('Delete alpha?');
    expect(dialog.textContent).toContain('Gone for good.');
    await clickDialogButton('Delete');

    expect(await answer).toBe(true);
    expect(await hasOpenDialog()).toBe(false);
  });

  it('resolves false when cancelled or dismissed with Escape', async () => {
    const service = TestBed.inject(DialogService);

    const cancelled = service.confirm(options);
    await clickDialogButton('Cancel');
    expect(await cancelled).toBe(false);

    const escaped = service.confirm(options);
    (await openDialog()).dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Escape', keyCode: 27, bubbles: true }),
    );
    expect(await escaped).toBe(false);
  });
});
