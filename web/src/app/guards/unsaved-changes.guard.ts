import { inject } from '@angular/core';
import { CanDeactivateFn } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { DialogService } from '../services/dialog.service';
import { UnsavedChangesService } from '../services/unsaved-changes.service';

/**
 * Asks before leaving a page with unsaved edits. Not when the session has ended: the user has to
 * sign in again, and staying would not let them save.
 */
export const unsavedChangesGuard: CanDeactivateFn<unknown> = () => {
  const [auth, dialogs, unsaved] = [
    inject(AuthService),
    inject(DialogService),
    inject(UnsavedChangesService),
  ];
  if (!auth.user() || !unsaved.hasChanges()) {
    return true;
  }
  return dialogs.confirm({
    title: 'Leave without saving?',
    message: 'Your changes on this page are not saved yet and will be lost.',
    confirmLabel: 'Leave without saving',
    danger: true,
  });
};
