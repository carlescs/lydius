import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CodeDiffComponent } from '../../../../components/code-diff/code-diff.component';
import { CodeViewerComponent } from '../../../../components/code-viewer/code-viewer.component';
import { PageHeaderComponent } from '../../../../components/page-header/page-header.component';
import { SeverityBadgeComponent } from '../../../../components/severity-badge/severity-badge.component';
import { ShortShaPipe } from '../../../../pipes/short-sha.pipe';
import { RulesService } from '../../../rules/services/rules.service';
import { FindingKindPipe } from '../../pipes/finding-kind.pipe';
import { AnalysesService } from '../../services/analyses.service';
import { PageErrorComponent } from '../../../../components/page-error/page-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { pageTitle } from '../../../../services/page-title';
import { nameProjectMenu } from '../../../projects/project-menus';

/**
 * `/projects/:projectId/analyses/:analysisId/fixed/:findingId`: a finding of the baseline that the analysis no longer
 * reports, with the code as it was next to the code that fixed it (ADR 0041). The "after" side is
 * what the fixing scan found where the finding's code was; scans that did not upload it (older
 * CLIs, `--no-snippets`, secrets) show the code as it was alone.
 */
@Component({
  selector: 'app-fixed-finding-page',
  imports: [
    SkeletonComponent,
    PageErrorComponent,
    RouterLink,
    CodeDiffComponent,
    CodeViewerComponent,
    PageHeaderComponent,
    SeverityBadgeComponent,
    ShortShaPipe,
    FindingKindPipe,
  ],
  templateUrl: './fixed-finding-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FixedFindingPageComponent {
  private readonly service = inject(AnalysesService);

  /** Route parameters: the fixing analysis and the baseline's finding. */
  readonly projectId = input('');
  readonly analysisId = input.required<string>();
  readonly findingId = input.required<string>();

  protected readonly detail = this.service.fixedFinding(this.analysisId, this.findingId);
  private readonly projectMenuName = nameProjectMenu(() => {
    const d = this.detail.hasValue() ? this.detail.value() : undefined;
    return d && { id: d.projectId, name: d.projectName };
  });
  private readonly tabTitle = pageTitle(this.detail, (d) => [
    `Fixed: ${this.rule()?.name ?? d.finding.ruleId}`,
    d.projectName,
  ]);
  private readonly rules = inject(RulesService).rules();

  /** The rule that reported the finding; null for dependency advisories and rules no plugin describes. */
  protected readonly rule = computed(() => {
    const d = this.detail.value();
    return d ? (this.rules.value().find((r) => r.id === d.finding.ruleId) ?? null) : null;
  });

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
