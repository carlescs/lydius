import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { CopyButtonComponent } from '../../../../components/copy-button/copy-button.component';
import { AuthService } from '../../../../services/auth.service';
import { CiService, ciServiceOf, ciSnippets, FEED_PLACEHOLDER } from '../../models/ci-snippets';
import { ProjectDetail } from '../../models/project.model';

/** How to run a project's first scan: the token, and a configuration to copy for its CI service. */
@Component({
  selector: 'app-ci-setup',
  imports: [RouterLink, CopyButtonComponent],
  templateUrl: './ci-setup.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CiSetupComponent {
  /** The dashboard is served by the Lydius server itself, so its address is the CLI's `--server`. */
  private readonly serverUrl = inject(DOCUMENT).location.origin;

  readonly project = input.required<ProjectDetail>();

  protected readonly isAdmin = inject(AuthService).isAdmin;
  protected readonly feed = FEED_PLACEHOLDER;
  protected readonly snippets = computed(() =>
    ciSnippets(this.serverUrl, this.project().mainBranch),
  );
  protected readonly service = linkedSignal<CiService>(() => ciServiceOf(this.project().repoUrl));
  protected readonly snippet = computed(
    () => this.snippets().find((s) => s.id === this.service()) ?? this.snippets()[0],
  );
}
