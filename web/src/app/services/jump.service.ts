import { Dialog } from '@angular/cdk/dialog';
import { createGlobalPositionStrategy } from '@angular/cdk/overlay';
import { inject, Injectable, Injector } from '@angular/core';

/** `jump` finds projects, pages and issues; `project` only changes project, keeping the page. */
export type JumpMode = 'jump' | 'project';

export interface JumpDialogData {
  readonly mode: JumpMode;
}

/** Opens the dialog that goes anywhere by name (ADR 0084). Its code is loaded when it is first opened. */
@Injectable({ providedIn: 'root' })
export class JumpService {
  private readonly dialog = inject(Dialog);
  private readonly injector = inject(Injector);
  private opening = false;

  /** Does nothing while a dialog is open: it may hold something the user has not finished. */
  async open(mode: JumpMode = 'jump'): Promise<void> {
    if (this.opening || this.dialog.openDialogs.length > 0) return;
    this.opening = true;
    try {
      const { JumpDialogComponent } =
        await import('../features/jump/components/jump-dialog/jump-dialog.component');
      this.dialog.open<void, JumpDialogData>(JumpDialogComponent, {
        data: { mode },
        ariaLabel: mode === 'project' ? 'Switch project' : 'Search',
        autoFocus: 'input',
        // From the top, so the field stays put while the list below it changes.
        positionStrategy: createGlobalPositionStrategy(this.injector)
          .centerHorizontally()
          .top('12dvh'),
      });
    } finally {
      this.opening = false;
    }
  }
}
