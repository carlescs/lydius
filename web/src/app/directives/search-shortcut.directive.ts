import { Directive, ElementRef, inject } from '@angular/core';
import { isShortcutKey } from '../services/keyboard';
import { useShortcuts } from '../services/shortcuts.service';

/** `/` puts the cursor in this search box, as on most sites, unless the user is typing elsewhere. */
@Directive({
  selector: 'input[appSearchShortcut]',
  host: { 'aria-keyshortcuts': '/', '(document:keydown)': 'onKeydown($event)' },
})
export class SearchShortcutDirective {
  private readonly input = inject<ElementRef<HTMLInputElement>>(ElementRef).nativeElement;

  constructor() {
    useShortcuts([{ keys: ['/'], action: 'Search the list' }]);
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key !== '/' || !isShortcutKey(event)) return;
    event.preventDefault();
    this.input.focus();
  }
}
