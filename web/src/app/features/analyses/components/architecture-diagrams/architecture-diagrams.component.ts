import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import { AnalysesService } from '../../services/analyses.service';
import {
  ArchitectureGraphCanvasComponent,
  ArchitectureGraphGranularity,
} from './architecture-graph-canvas.component';
import { ArchitectureMainSequenceComponent } from './architecture-main-sequence.component';
import {
  ArchitectureTreemapComponent,
  TreemapColorMetric,
  TreemapSizeMetric,
} from './architecture-treemap.component';

export type ArchitectureDiagramKind = 'graph' | 'main-sequence' | 'treemap';

/**
 * Interactive D3 architecture diagrams for an analysis:
 * - Force-directed Module / Type Dependency Graph (Canvas + D3 zoom/drag/quadtree)
 * - Main Sequence (Instability I vs Abstractness A) scatter/bubble chart
 * - Zoomable Module -> Type Coupling & Cohesion Treemap
 */
@Component({
  selector: 'app-architecture-diagrams',
  imports: [
    SkeletonComponent,
    LoadErrorComponent,
    ArchitectureGraphCanvasComponent,
    ArchitectureMainSequenceComponent,
    ArchitectureTreemapComponent,
  ],
  templateUrl: './architecture-diagrams.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col gap-3' },
})
export class ArchitectureDiagramsComponent {
  private readonly service = inject(AnalysesService);
  private readonly document = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);

  readonly analysisId = input.required<string>();
  readonly language = input<string | undefined>(undefined);

  protected readonly diagram = signal<ArchitectureDiagramKind>('graph');
  protected readonly granularity = signal<ArchitectureGraphGranularity>('modules');
  protected readonly searchQuery = signal('');
  protected readonly filterToMatches = signal(false);
  protected readonly showAllLabels = signal(false);
  protected readonly treemapSizeBy = signal<TreemapSizeMetric>('ce');
  protected readonly treemapColorBy = signal<TreemapColorMetric>('lcom4');
  protected readonly isFullscreen = signal(false);

  protected readonly graphData = this.service.architectureGraph(this.analysisId, this.language);

  protected readonly hasData = computed(() => {
    const d = this.graphData.value();
    return Boolean(d && (d.modules.length > 0 || d.types.length > 0));
  });

  constructor() {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape' && this.isFullscreen()) {
        this.isFullscreen.set(false);
      }
    };
    this.document.addEventListener('keydown', onKeyDown);
    this.destroyRef.onDestroy(() => this.document.removeEventListener('keydown', onKeyDown));

    effect(() => {
      this.document.body.style.overflow = this.isFullscreen() ? 'hidden' : '';
    });
    this.destroyRef.onDestroy(() => {
      this.document.body.style.overflow = '';
    });
  }

  protected toggleFullscreen(): void {
    this.isFullscreen.update((v) => !v);
  }
}
