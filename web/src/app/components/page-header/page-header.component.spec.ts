import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PageHeaderComponent } from './page-header.component';

@Component({
  imports: [PageHeaderComponent],
  template: `
    <app-page-header>
      <a pageBreadcrumb href="/projects">Projects</a>
      <h1 pageTitle>Title</h1>
      <p pageSubtitle>Subtitle</p>
      <button pageActions type="button">Act</button>
    </app-page-header>
  `,
})
class HostComponent {}

describe('PageHeaderComponent', () => {
  it('puts the breadcrumb in a labelled nav, and the title, subtitle and actions in the header', async () => {
    const fixture = TestBed.createComponent(HostComponent);
    await fixture.whenStable();
    const header = fixture.nativeElement.querySelector('header') as HTMLElement;

    const nav = header.querySelector('nav[aria-label="Breadcrumb"]');
    expect(nav?.textContent).toContain('Projects');
    expect(header.querySelector('h1')?.textContent).toBe('Title');
    expect(header.textContent).toContain('Subtitle');
    expect(header.querySelector('button')?.textContent).toBe('Act');
  });
});
