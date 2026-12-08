import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ProjectPickerComponent } from './project-picker.component';

describe('ProjectPickerComponent', () => {
  let fixture: ComponentFixture<ProjectPickerComponent>;
  let emitted: (readonly string[])[];

  beforeEach(() => {
    fixture = TestBed.createComponent(ProjectPickerComponent);
    fixture.componentRef.setInput('projects', [
      { id: 'a', name: 'alpha' },
      { id: 'b', name: 'beta' },
    ]);
    // 'gone' is no longer listed: it is kept, not dropped.
    fixture.componentRef.setInput('hidden', ['b', 'gone']);
    emitted = [];
    fixture.componentInstance.hiddenChange.subscribe((h) => emitted.push(h));
    fixture.detectChanges();
  });

  afterEach(() => fixture.destroy());

  function openPanel(): HTMLElement {
    (fixture.nativeElement as HTMLElement).querySelector('button')!.click();
    fixture.detectChanges();
    return document.querySelector<HTMLElement>('[role=dialog]')!;
  }

  const button = (panel: HTMLElement, label: string) =>
    [...panel.querySelectorAll('button')].find((b) => b.textContent?.trim() === label)!;

  it('says how many projects are shown and opens the list', () => {
    const toggle = (fixture.nativeElement as HTMLElement).querySelector('button')!;
    expect(toggle.textContent?.trim()).toBe('1 of 2');
    expect(toggle.getAttribute('aria-expanded')).toBe('false');

    const panel = openPanel();

    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    const boxes = [...panel.querySelectorAll<HTMLInputElement>('input[type=checkbox]')];
    expect(boxes.map((b) => b.checked)).toEqual([true, false]);
  });

  it('emits the whole hidden list when a project is shown or hidden', () => {
    const boxes = [...openPanel().querySelectorAll<HTMLInputElement>('input[type=checkbox]')];

    boxes[0].click();
    boxes[1].click();

    expect(emitted).toEqual([['b', 'gone', 'a'], ['gone']]);
  });

  it('shows or hides every project at once', () => {
    const panel = openPanel();

    button(panel, 'Show all').click();
    button(panel, 'Hide all').click();

    expect(emitted).toEqual([['gone'], ['b', 'gone', 'a']]);
  });

  it('closes with Escape', () => {
    const panel = openPanel();

    panel.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();

    expect(document.querySelector('[role=dialog]')).toBeNull();
  });
});
