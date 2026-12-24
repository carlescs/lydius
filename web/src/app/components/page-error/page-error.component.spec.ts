import { HttpErrorResponse } from '@angular/common/http';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { PageErrorComponent } from './page-error.component';

@Component({
  imports: [PageErrorComponent],
  template: `<app-page-error
    [error]="error()"
    missingTitle="Thing not found"
    missingText="It may be gone."
    backLink="/things"
    backLabel="All things"
    (retry)="retries = retries + 1"
    >Could not load this thing.</app-page-error
  >`,
})
class HostComponent {
  readonly error = signal<unknown>(new HttpErrorResponse({ status: 404 }));
  retries = 0;
}

describe('PageErrorComponent', () => {
  function render(status: number) {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(HostComponent);
    fixture.componentInstance.error.set(new HttpErrorResponse({ status }));
    fixture.detectChanges();
    return { host: fixture.componentInstance, element: fixture.nativeElement as HTMLElement };
  }

  it('says that something missing does not exist, with a way on and no retry', () => {
    const { element } = render(404);

    expect(element.querySelector('h1')?.textContent).toBe('Thing not found');
    expect(element.querySelector('a')?.getAttribute('href')).toBe('/things');
    expect(element.querySelector('button')).toBeNull();
    expect(element.textContent).not.toContain('Could not load this thing.');
  });

  it('offers to try again after any other error', () => {
    const { element, host } = render(500);

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'Could not load this thing.',
    );
    element.querySelector('button')!.click();
    expect(host.retries).toBe(1);
  });
});
