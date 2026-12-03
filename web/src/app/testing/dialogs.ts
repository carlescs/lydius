import { TestBed } from '@angular/core/testing';

/**
 * The open CDK dialog, the most recent if several. Dialogs render in the overlay container on
 * `document.body`, not inside the fixture. Fails the test when none is open.
 */
export async function openDialog(): Promise<HTMLElement> {
  await new Promise((resolve) => setTimeout(resolve));
  TestBed.tick();
  const dialogs = document.querySelectorAll<HTMLElement>('.cdk-dialog-container');
  const dialog = dialogs.item(dialogs.length - 1);
  if (!dialog) {
    throw new Error('No dialog is open.');
  }
  return dialog;
}

/** Whether any CDK dialog is open. */
export async function hasOpenDialog(): Promise<boolean> {
  await new Promise((resolve) => setTimeout(resolve));
  TestBed.tick();
  return document.querySelector('.cdk-dialog-container') !== null;
}

/** Clicks the open dialog's button whose text contains `text`. */
export async function clickDialogButton(text: string): Promise<void> {
  const dialog = await openDialog();
  const button = [...dialog.querySelectorAll('button')].find((b) => b.textContent?.includes(text));
  if (!button) {
    throw new Error(`The dialog has no "${text}" button.`);
  }
  button.click();
  // Let the dialog close and the caller's promise continue.
  await new Promise((resolve) => setTimeout(resolve));
  TestBed.tick();
}
