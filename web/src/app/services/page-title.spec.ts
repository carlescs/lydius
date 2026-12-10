import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Title } from '@angular/platform-browser';
import { pageTitle } from './page-title';

@Component({ template: '' })
class PageComponent {
  readonly name = signal<string | null>(null);

  constructor() {
    pageTitle({ hasValue: () => !!this.name(), value: () => this.name() }, (name) => [
      name,
      null,
      'alpha',
    ]);
  }
}

describe('pageTitle', () => {
  it('keeps the route title while loading, then names the page', async () => {
    const title = TestBed.inject(Title);
    title.setTitle('Finding · Lydius');
    const fixture = TestBed.createComponent(PageComponent);
    await fixture.whenStable();
    expect(title.getTitle()).toBe('Finding · Lydius');

    fixture.componentInstance.name.set('SQL injection');
    await fixture.whenStable();
    expect(title.getTitle()).toBe('SQL injection · alpha · Lydius');
  });
});
