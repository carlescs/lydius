import { ShortcutsDialogComponent } from '../components/shortcuts-dialog/shortcuts-dialog.component';
import { Dialog } from '@angular/cdk/dialog';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  ConfirmDialogComponent,
  ConfirmOptions,
} from '../components/confirm-dialog/confirm-dialog.component';

/**
 * Asks the user to confirm an action in a CDK dialog. Other dialogs open with the CDK `Dialog`
 * directly; their component puts `dialog-panel` on its host for the shared look.
 */
@Injectable({ providedIn: 'root' })
export class DialogService {
  private readonly dialog = inject(Dialog);

  /** Resolves to `true` only when the user confirms; Escape, the backdrop and Cancel say no. */
  confirm(options: ConfirmOptions): Promise<boolean> {
    const ref = this.dialog.open<boolean, ConfirmOptions>(ConfirmDialogComponent, {
      data: options,
      role: 'alertdialog',
      ariaLabelledBy: 'confirm-dialog-title',
      ariaDescribedBy: 'confirm-dialog-message',
      // Start on Cancel, so a stray Enter does not destroy anything.
      autoFocus: '[data-autofocus]',
    });
    return firstValueFrom(ref.closed).then((result) => result === true);
  }

  /** Lists the keyboard shortcuts; a second `?` while it is open does nothing. */
  showShortcuts(): void {
    if (
      this.dialog.openDialogs.some((d) => d.componentInstance instanceof ShortcutsDialogComponent)
    ) {
      return;
    }
    this.dialog.open(ShortcutsDialogComponent, {
      ariaLabelledBy: 'shortcuts-dialog-title',
      autoFocus: '[data-autofocus]',
    });
  }
}
