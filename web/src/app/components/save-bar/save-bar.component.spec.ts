import { TestBed } from '@angular/core/testing';
import { SaveBarComponent } from './save-bar.component';

describe('SaveBarComponent', () => {
  function render(inputs: Record<string, unknown>) {
    const fixture = TestBed.createComponent(SaveBarComponent);
    for (const [name, value] of Object.entries(inputs)) fixture.componentRef.setInput(name, value);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const [discard, save] = element.querySelectorAll('button');
    return { element, discard, save, bar: fixture.componentInstance };
  }

  it('has nothing to save without changes', () => {
    const { element, discard, save } = render({ changes: '' });
    expect(element.textContent).toContain('No unsaved changes');
    expect(discard.disabled && save.disabled).toBe(true);
  });

  it('saves and discards changes', () => {
    const { element, discard, save, bar } = render({ changes: '2 rules changed' });
    const done: string[] = [];
    bar.save.subscribe(() => done.push('save'));
    bar.discard.subscribe(() => done.push('discard'));
    save.click();
    discard.click();
    expect(element.textContent).toContain('2 rules changed');
    expect(done).toEqual(['save', 'discard']);
  });

  it('says why it cannot save, and that saving failed', () => {
    const { element, discard, save } = render({
      changes: '1 rule changed',
      problem: 'Enter a number.',
      error: 'The server is away.',
    });
    expect(save.disabled).toBe(true);
    expect(discard.disabled).toBe(false);
    expect(element.textContent).toContain('Enter a number.');
    expect(element.querySelector('[role="alert"]')?.textContent).toBe('The server is away.');
  });
});
