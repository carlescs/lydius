import { TestBed } from '@angular/core/testing';
import { ToastService } from '../../services/toast.service';
import { ToastOutletComponent } from './toast-outlet.component';

describe('ToastOutletComponent', () => {
  it('shows the toasts in a live region and closes them', async () => {
    const fixture = TestBed.createComponent(ToastOutletComponent);
    const toasts = TestBed.inject(ToastService);
    toasts.show('Settings saved.');
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('[aria-live="polite"]')?.textContent).toContain('Settings saved.');

    element.querySelector<HTMLButtonElement>('button[aria-label="Close"]')!.click();
    await fixture.whenStable();
    expect(element.querySelectorAll('[data-testid="toast"]')).toHaveLength(0);
  });
});
