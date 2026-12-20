import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { LoadErrorComponent } from '../../../../components/load-error/load-error.component';
import { SkeletonComponent } from '../../../../components/skeleton/skeleton.component';
import {
  ArchitectureFilter,
  ArchitectureLevel,
  ArchitectureView,
} from '../../models/architecture.model';
import { AnalysesService } from '../../services/analyses.service';
import { ArchitectureGraphCanvasComponent } from './architecture-graph-canvas.component';
import { ArchitectureMainSequenceComponent } from './architecture-main-sequence.component';
import { ArchitectureMapComponent } from './architecture-map.component';
import {
  ArchitectureTreemapComponent,
  TreemapColorMetric,
  TreemapSizeMetric,
} from './architecture-treemap.component';

const VIEWS: readonly { readonly id: ArchitectureView; readonly label: string }[] = [
  { id: 'graph', label: 'Dependency graph' },
  { id: 'map', label: 'Architecture map' },
  { id: 'main-sequence', label: 'Main sequence' },
  { id: 'treemap', label: 'Treemap' },
];

/**
 * Interactive D3 architecture diagrams for an analysis (ADR 0068, 0071):
 * - the module or type dependency graph, with its dependency cycles;
 * - a SonarQube-inspired hierarchical architecture map (left-to-right layered containers);
 * - the main sequence (instability against abstractness) of the modules;
 * - a treemap of modules and their types, coloured against the project's limits.
 *
 * The page's search and language filter the diagrams as they filter the tables. Which diagram, level and node are on
 * show, and whether only cycles are, live in the query string through `filter` and `filterChange` (ADR 0006).
 */
@Component({
  selector: 'app-architecture-diagrams',
  imports: [
    SkeletonComponent,
    LoadErrorComponent,
    ArchitectureGraphCanvasComponent,
    ArchitectureMapComponent,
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
  /** For links to the analysis's findings; none when missing. */
  readonly projectId = input<string | undefined>(undefined);
  readonly filter = input<ArchitectureFilter>({ sort: 'Coupling', page: 1 });
  readonly filterChange = output<Partial<ArchitectureFilter>>();

  protected readonly views = VIEWS;
  protected readonly view = computed<ArchitectureView>(() => this.filter().view ?? 'graph');
  protected readonly level = computed<ArchitectureLevel>(() => this.filter().level ?? 'modules');
  protected readonly searchQuery = computed(() => this.filter().q ?? '');
  protected readonly selectedId = computed(() => this.filter().node ?? null);
  protected readonly cyclesOnly = computed(() => this.filter().cycles === true);
  private readonly language = computed(() => this.filter().language);

  protected readonly filterToMatches = signal(false);
  protected readonly showAllLabels = signal(false);
  protected readonly showAllEdges = signal(false);
  protected readonly treemapSizeBy = signal<TreemapSizeMetric>('methods');
  protected readonly treemapColorBy = signal<TreemapColorMetric>('health');
  protected readonly isFullscreen = signal(false);

  protected readonly graphData = this.service.architectureGraph(this.analysisId, this.language);

  protected readonly hasData = computed(() => {
    const d = this.graphData.value();
    return Boolean(d && (d.modules.length > 0 || d.types.length > 0));
  });

  /** The cycles at the level the graph shows. */
  protected readonly cycleCount = computed(() => {
    const d = this.graphData.value();
    if (!d) return 0;
    return (this.level() === 'modules' ? d.moduleCycles : d.typeCycles).length;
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

  protected setView(view: ArchitectureView): void {
    if (view !== this.view()) this.filterChange.emit({ view, node: undefined });
  }

  protected setLevel(level: ArchitectureLevel): void {
    if (level !== this.level()) this.filterChange.emit({ level, node: undefined });
  }

  protected setCyclesOnly(cycles: boolean): void {
    this.filterChange.emit({ cycles: cycles || undefined, node: undefined });
  }

  protected select(node: string | null): void {
    if (node !== this.selectedId()) this.filterChange.emit({ node: node ?? undefined });
  }

  /** Narrows the page (diagrams and tables) to a module or type by name. */
  protected search(q: string): void {
    this.filterChange.emit({ q, page: 1 });
  }

  /** From the main sequence to the module in the dependency graph. */
  protected showInGraph(module: string): void {
    this.filterChange.emit({ view: 'graph', level: 'modules', node: module });
  }

  protected toggleFullscreen(): void {
    this.isFullscreen.update((v) => !v);
  }
}
