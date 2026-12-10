import { DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';

/** The keyboard shortcuts of the dashboard, opened with `?` (`DialogService.showShortcuts`). */
@Component({
  selector: 'app-shortcuts-dialog',
  templateUrl: './shortcuts-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'dialog-panel' },
})
export class ShortcutsDialogComponent {
  protected readonly ref = inject(DialogRef);

  protected readonly shortcuts: readonly { keys: readonly string[]; action: string }[] = [
    { keys: ['/'], action: 'Search the list' },
    { keys: ['j'], action: 'Next finding' },
    { keys: ['k'], action: 'Previous finding' },
    { keys: ['?'], action: 'Show these shortcuts' },
    { keys: ['Esc'], action: 'Close a dialog or the full-screen view' },
  ];
}
