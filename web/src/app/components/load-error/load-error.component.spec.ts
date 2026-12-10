import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LoadErrorComponent } from './load-error.component';

@Component({
  imports: [LoadErrorComponent],
  template: `<app-load-error (retry)="retries.set(retries() + 1)"
    >Could not load this.</app-load-error
  >`,
})
class HostComponent {
  readonly retries = signal(0);
}

describe('LoadErrorComponent', () => {
  it('shows the message as an alert and asks to try again', async () => {
    const fixture = TestBed.createComponent(HostComponent);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Could not load this.');
    element.querySelector('button')!.click();
    expect(fixture.componentInstance.retries()).toBe(1);
  });
});
