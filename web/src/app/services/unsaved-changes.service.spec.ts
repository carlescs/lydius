import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { trackUnsavedChanges, UnsavedChangesService } from './unsaved-changes.service';

@Component({ template: '' })
class FormComponent {
  readonly dirty = signal(false);

  constructor() {
    trackUnsavedChanges(this.dirty);
  }
}

describe('UnsavedChangesService', () => {
  it('has changes while any form on the page is dirty', () => {
    const service = TestBed.inject(UnsavedChangesService);
    const first = TestBed.createComponent(FormComponent);
    TestBed.createComponent(FormComponent);
    expect(service.hasChanges()).toBe(false);

    first.componentInstance.dirty.set(true);
    expect(service.hasChanges()).toBe(true);

    first.destroy();
    expect(service.hasChanges()).toBe(false);
  });

  it('forgets the forms once their changes no longer matter', () => {
    const service = TestBed.inject(UnsavedChangesService);
    TestBed.createComponent(FormComponent).componentInstance.dirty.set(true);

    service.forget();

    expect(service.hasChanges()).toBe(false);
  });
});
