import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CodeViewerComponent } from '../../../../components/code-viewer/code-viewer.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { PackageRefPipe } from '../../pipes/package-ref.pipe';
import { AnalysesService } from '../../services/analyses.service';

/**
 * `/analyses/:analysisId/findings/:findingId`: one finding, with the lines of code it points at.
 * Code comes from the CLI (a few lines around the finding), as the server never sees the repository.
 * A vulnerable dependency shows its dependency paths instead: how it gets into the project.
 */
@Component({
  selector: 'app-finding-page',
  imports: [RouterLink, CodeViewerComponent, SeverityBadgeComponent, ShortShaPipe, PackageRefPipe],
  templateUrl: './finding-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FindingPageComponent {
  private readonly service = inject(AnalysesService);

  /** Route parameters. */
  readonly analysisId = input.required<string>();
  readonly findingId = input.required<string>();

  protected readonly detail = this.service.finding(this.analysisId, this.findingId);

  protected readonly highlight = computed(() => {
    const d = this.detail.value();
    const line = d?.finding.line;
    return line ? { start: line, end: Math.max(line, d.endLine ?? line) } : null;
  });

  protected readonly location = computed(() => {
    const d = this.detail.value();
    if (!d) return '';
    const { filePath, line } = d.finding;
    if (!line) return filePath;
    return d.endLine && d.endLine > line
      ? `${filePath}:${line}-${d.endLine}`
      : `${filePath}:${line}`;
  });
}
