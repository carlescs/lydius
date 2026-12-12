import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LiveUpdatesService } from '../../services/live-updates.service';
import { LiveIndicatorComponent } from './live-indicator.component';

describe('LiveIndicatorComponent', () => {
  const connected = signal(false);
  const settled = signal(false);
  const reconnect = vi.fn();
  let fixture: ComponentFixture<LiveIndicatorComponent>;

  beforeEach(() => {
    connected.set(false);
    settled.set(false);
    reconnect.mockClear();
    TestBed.configureTestingModule({
      providers: [{ provide: LiveUpdatesService, useValue: { connected, settled, reconnect } }],
    });
    fixture = TestBed.createComponent(LiveIndicatorComponent);
  });

  const button = () => fixture.nativeElement.querySelector('button') as HTMLButtonElement | null;
  const render = async () => {
    fixture.detectChanges();
    await fixture.whenStable();
  };

  it('shows nothing until the first connection attempt has an answer', async () => {
    await render();
    expect(button()).toBeNull();
  });

  it('says Live while connected, without a way to click', async () => {
    settled.set(true);
    connected.set(true);
    await render();
    expect(button()?.textContent).toContain('Live');
    expect(button()?.disabled).toBe(true);
  });

  it('warns once the connection is lost, and a click reconnects', async () => {
    settled.set(true);
    await render();
    expect(button()?.textContent).toContain('Reconnecting…');

    button()?.click();

    expect(reconnect).toHaveBeenCalledOnce();
  });
});
