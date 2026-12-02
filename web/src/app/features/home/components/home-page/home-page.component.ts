import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ServerInfoService } from '../../../../services/server-info.service';

@Component({
  selector: 'app-home-page',
  imports: [RouterLink],
  templateUrl: './home-page.component.html',
  styleUrl: './home-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomePageComponent {
  private readonly serverInfo = inject(ServerInfoService).info;

  protected readonly status = computed(() => {
    if (this.serverInfo.isLoading()) {
      return { kind: 'loading', text: 'Connecting to server…' } as const;
    }
    const info = this.serverInfo.hasValue() ? this.serverInfo.value() : undefined;
    return info
      ? ({ kind: 'online', text: `${info.name} ${info.version}` } as const)
      : ({ kind: 'offline', text: 'Server unreachable' } as const);
  });
}
