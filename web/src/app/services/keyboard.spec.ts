import { isShortcutKey } from './keyboard';

describe('isShortcutKey', () => {
  function press(target: EventTarget, init: KeyboardEventInit = {}): KeyboardEvent {
    let seen: KeyboardEvent | undefined;
    target.addEventListener('keydown', (e) => (seen = e as KeyboardEvent), { once: true });
    target.dispatchEvent(new KeyboardEvent('keydown', { key: 'j', bubbles: true, ...init }));
    return seen!;
  }

  it('takes plain keys on the page, not in fields, dialogs or with modifiers', () => {
    const div = document.createElement('div');
    const input = document.createElement('input');
    const dialog = document.createElement('div');
    dialog.setAttribute('role', 'dialog');
    const inDialog = document.createElement('button');
    dialog.appendChild(inDialog);
    document.body.append(div, input, dialog);

    expect(isShortcutKey(press(div))).toBe(true);
    expect(isShortcutKey(press(div, { ctrlKey: true }))).toBe(false);
    expect(isShortcutKey(press(input))).toBe(false);
    expect(isShortcutKey(press(inDialog))).toBe(false);

    div.remove();
    input.remove();
    dialog.remove();
  });
});
