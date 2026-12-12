import { TestBed } from '@angular/core/testing';
import { toastMessages } from '../../testing/toasts';
import { CopyButtonComponent } from './copy-button.component';

describe('CopyButtonComponent', () => {
  function render() {
    const fixture = TestBed.createComponent(CopyButtonComponent);
    fixture.componentRef.setInput('value', 'abc1234def');
    fixture.componentRef.setInput('label', 'commit SHA');
    fixture.detectChanges();
    return fixture.nativeElement.querySelector('button') as HTMLButtonElement;
  }

  afterEach(() => vi.unstubAllGlobals());

  it('copies the value and says so', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    vi.stubGlobal('navigator', { ...navigator, clipboard: { writeText } });
    const button = render();
    expect(button.getAttribute('aria-label')).toBe('Copy the commit SHA');

    button.click();
    await new Promise((resolve) => setTimeout(resolve));

    expect(writeText).toHaveBeenCalledWith('abc1234def');
    expect(toastMessages()).toContain('Copied the commit SHA.');
  });

  it('says when the clipboard is not available', async () => {
    const writeText = vi.fn().mockRejectedValue(new Error('denied'));
    vi.stubGlobal('navigator', { ...navigator, clipboard: { writeText } });
    render().click();
    await new Promise((resolve) => setTimeout(resolve));

    expect(toastMessages()).toContain('Could not copy the commit SHA.');
  });
});
