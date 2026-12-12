import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SearchShortcutDirective } from './search-shortcut.directive';

@Component({
  imports: [SearchShortcutDirective],
  template: '<input appSearchShortcut type="search" /><textarea></textarea>',
})
class HostComponent {}

describe('SearchShortcutDirective', () => {
  it('puts the cursor in the search box on /, unless typing elsewhere', () => {
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    document.body.appendChild(el);
    const input = el.querySelector('input')!;
    const other = el.querySelector('textarea')!;
    expect(input.getAttribute('aria-keyshortcuts')).toBe('/');

    document.body.dispatchEvent(new KeyboardEvent('keydown', { key: '/', bubbles: true }));
    expect(document.activeElement).toBe(input);

    other.focus();
    other.dispatchEvent(new KeyboardEvent('keydown', { key: '/', bubbles: true }));
    expect(document.activeElement).toBe(other);
    el.remove();
  });
});
