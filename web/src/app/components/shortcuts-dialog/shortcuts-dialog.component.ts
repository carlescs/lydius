import { DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ShortcutsService } from '../../services/shortcuts.service';

/** The keyboard shortcuts that work on the page, opened with `?` (`DialogService.showShortcuts`). */
@Component({
  selector: 'app-shortcuts-dialog',
  templateUrl: './shortcuts-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'dialog-panel' },
})
export class ShortcutsDialogComponent {
  protected readonly ref = inject(DialogRef);

  protected readonly shortcuts = inject(ShortcutsService).available();
}
