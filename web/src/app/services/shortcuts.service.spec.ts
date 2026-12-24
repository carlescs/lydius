import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ShortcutsService, useShortcuts } from './shortcuts.service';

@Component({ template: '' })
class PageComponent {
  constructor() {
    useShortcuts([{ keys: ['j'], action: 'Next issue' }]);
    useShortcuts([{ keys: ['j'], action: 'Next issue' }]);
  }
}

describe('ShortcutsService', () => {
  it('lists the shortcuts of the shown page once, then the global ones', () => {
    const service = TestBed.inject(ShortcutsService);
    const actions = () => service.available().map((s) => s.action);
    expect(actions()).not.toContain('Next issue');

    const fixture = TestBed.createComponent(PageComponent);
    expect(actions().filter((a) => a === 'Next issue')).toHaveLength(1);
    expect(actions()).toContain('Show these shortcuts');

    fixture.destroy();
    expect(actions()).not.toContain('Next issue');
  });
});
