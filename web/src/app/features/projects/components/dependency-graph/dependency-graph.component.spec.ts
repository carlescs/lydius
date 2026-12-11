import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { dependency } from '../../../../testing/fixtures';
import { DependencyFilter } from '../../models/dependency.model';
import { DependencyGraphComponent } from './dependency-graph.component';

describe('DependencyGraphComponent', () => {
  const items = [
    dependency({ id: 1, name: 'mkdirp', version: '1.0.4', dependsOn: [2] }),
    dependency({
      id: 2,
      name: 'minimist',
      version: '0.0.8',
      isDirect: false,
      advisories: [{ id: 'GHSA-1', severity: 'Critical', findingId: 10 }],
    }),
    dependency({ id: 3, name: 'lodash', version: '4.17.20' }),
  ];

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [DependencyGraphComponent],
      providers: [provideRouter([])],
    });
  });

  function render(filter: DependencyFilter = { vulnerableOnly: false }) {
    const fixture = TestBed.createComponent(DependencyGraphComponent);
    fixture.componentRef.setInput('items', items);
    fixture.componentRef.setInput('filter', filter);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.detectChanges();
    return fixture;
  }

  const element = (fixture: ComponentFixture<DependencyGraphComponent>) =>
    fixture.nativeElement as HTMLElement;

  const findNode = (fixture: ComponentFixture<DependencyGraphComponent>, name: string) =>
    [...element(fixture).querySelectorAll<SVGGElement>('g.graph-node')].find((n) =>
      n.getAttribute('aria-label')?.startsWith(`${name} `),
    );

  const buttonByText = (fixture: ComponentFixture<DependencyGraphComponent>, text: string) =>
    [...element(fixture).querySelectorAll('button')].find((b) => b.textContent?.trim() === text)!;

  it('renders nodes and directed links for all packages', () => {
    const fixture = render();

    const nodes = element(fixture).querySelectorAll('g.graph-node');
    const links = element(fixture).querySelectorAll('line.graph-link');
    expect(nodes.length).toBe(3);
    expect(links.length).toBe(1);
    expect(element(fixture).querySelector('svg[role="img"]')?.getAttribute('aria-label')).toContain(
      '3 packages and 1 dependency relationships, 1 with advisories',
    );
    for (const node of nodes) {
      expect(node.getAttribute('transform')).toMatch(/^translate\(-?\d+(\.\d+)?,-?\d+(\.\d+)?\)$/);
    }
  });

  it('filters from page inputs and shows an empty message when nothing matches', () => {
    const fixture = render({ vulnerableOnly: true });
    expect(element(fixture).querySelectorAll('g.graph-node').length).toBe(2);
    expect(element(fixture).querySelectorAll('line.graph-link').length).toBe(1);

    fixture.componentRef.setInput('filter', { query: 'missing', vulnerableOnly: false });
    fixture.detectChanges();
    expect(element(fixture).textContent).toContain('No dependencies match these filters.');
    expect(element(fixture).querySelector('svg[role="img"]')).toBeNull();
  });

  it('highlights matching packages when searching without hiding the graph', () => {
    const fixture = render();
    fixture.componentRef.setInput('searchQuery', 'mini');
    fixture.detectChanges();

    // All 3 nodes stay visible; only minimist is marked as a search match.
    expect(element(fixture).querySelectorAll('g.graph-node').length).toBe(3);
    expect(findNode(fixture, 'minimist')?.getAttribute('data-search-match')).toBe('true');
    expect(findNode(fixture, 'minimist')?.style.opacity).toBe('1');
    expect(findNode(fixture, 'lodash')?.getAttribute('data-search-match')).toBeNull();
    expect(findNode(fixture, 'lodash')?.style.opacity).toBe('0.22');
    expect(fixture.componentInstance.searchMatches().length).toBe(1);

    // Stepping to next match selects and opens the inspector for minimist.
    fixture.componentInstance.stepMatch(1);
    fixture.detectChanges();
    expect(
      element(fixture).querySelector('aside[aria-label="Selected package details"]')?.textContent,
    ).toContain('minimist');

    // Clearing the search removes search highlights while preserving selection; closing details restores full opacity.
    fixture.componentRef.setInput('searchQuery', '');
    fixture.detectChanges();
    expect(findNode(fixture, 'minimist')?.getAttribute('data-search-match')).toBeNull();
    expect(findNode(fixture, 'lodash')?.style.opacity).toBe('0.18');

    element(fixture)
      .querySelector<HTMLButtonElement>('button[aria-label="Close details"]')!
      .click();
    fixture.detectChanges();
    expect(findNode(fixture, 'lodash')?.style.opacity).toBe('1');
  });

  it('filters to matching packages and optionally includes outgoing dependencies', () => {
    const fixture = render();
    const showAllSpy = vi.fn();
    fixture.componentInstance.showAllPackages.subscribe(showAllSpy);

    fixture.componentRef.setInput('searchQuery', 'mkdirp');
    fixture.componentRef.setInput('filterToMatches', true);
    fixture.detectChanges();

    // Filter without dependencies: only mkdirp is shown.
    expect(element(fixture).querySelectorAll('g.graph-node').length).toBe(1);
    expect(findNode(fixture, 'mkdirp')).toBeDefined();
    expect(findNode(fixture, 'minimist')).toBeUndefined();
    expect(element(fixture).querySelectorAll('line.graph-link').length).toBe(0);

    // Enable Dependencies: mkdirp and its outgoing dependency minimist are shown.
    fixture.componentRef.setInput('includeDependencies', true);
    fixture.detectChanges();
    expect(element(fixture).querySelectorAll('g.graph-node').length).toBe(2);
    expect(findNode(fixture, 'mkdirp')?.getAttribute('data-search-match')).toBe('true');
    expect(findNode(fixture, 'minimist')?.getAttribute('data-search-match')).toBeNull();
    expect(element(fixture).querySelectorAll('line.graph-link').length).toBe(1);

    // Searching a non-existent name in Filter mode keeps the canvas empty overlay visible and offers recovery.
    fixture.componentRef.setInput('searchQuery', 'nonexistent');
    fixture.detectChanges();
    expect(element(fixture).textContent).toContain('No packages match');
    buttonByText(fixture, 'Show all packages').click();
    expect(showAllSpy).toHaveBeenCalledTimes(1);
  });

  it('opens the package inspector on click and navigates to connected packages', () => {
    const fixture = render();

    findNode(fixture, 'mkdirp')!.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    fixture.detectChanges();

    const aside = element(fixture).querySelector('aside[aria-label="Selected package details"]');
    expect(aside).not.toBeNull();
    expect(aside?.textContent).toContain('mkdirp');
    expect(aside?.textContent).toContain('Depends on (1)');
    expect(aside?.textContent).toContain('minimist');

    const minimistBtn = [...aside!.querySelectorAll('button')].find((b) =>
      b.textContent?.includes('minimist'),
    )!;
    minimistBtn.click();
    fixture.detectChanges();

    const updatedAside = element(fixture).querySelector(
      'aside[aria-label="Selected package details"]',
    )!;
    expect(updatedAside.textContent).toContain('minimist');
    expect(updatedAside.textContent).toContain('Required by (1)');
    const findingLink = updatedAside.querySelector('a');
    expect(findingLink?.getAttribute('href')).toBe('/projects/p1/analyses/a1/findings/10');

    updatedAside.querySelector<HTMLButtonElement>('button[aria-label="Close details"]')!.click();
    fixture.detectChanges();
    expect(element(fixture).querySelector('aside')).toBeNull();
  });

  it('shows a tooltip on hover and reveals all labels when showAllLabels is true', () => {
    const fixture = render();

    const minimistNode = findNode(fixture, 'minimist')!;
    minimistNode.dispatchEvent(new MouseEvent('mouseenter'));
    fixture.detectChanges();

    expect(element(fixture).textContent).toContain('Depends on 0 · Required by 1');
    expect(element(fixture).textContent).toContain('1 advisory');

    minimistNode.dispatchEvent(new MouseEvent('mouseleave'));
    fixture.detectChanges();
    expect(element(fixture).textContent).not.toContain('Depends on 0 · Required by 1');

    fixture.componentRef.setInput('showAllLabels', true);
    fixture.detectChanges();
    expect(minimistNode.querySelector<SVGTextElement>('text.node-label')?.style.display).toBe('');
  });

  it('shows package description in both the hover tooltip and the selected inspector', () => {
    const fixture = TestBed.createComponent(DependencyGraphComponent);
    fixture.componentRef.setInput('items', [
      dependency({
        id: 1,
        name: 'lodash',
        version: '4.17.21',
        description: 'Lodash modular utilities.',
      }),
      dependency({ id: 2, name: 'internal-pkg', version: '1.0.0', description: null }),
    ]);
    fixture.componentRef.setInput('filter', { vulnerableOnly: false });
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.detectChanges();

    const lodashNode = findNode(fixture, 'lodash')!;
    lodashNode.dispatchEvent(new MouseEvent('mouseenter'));
    fixture.detectChanges();
    expect(element(fixture).textContent).toContain('Lodash modular utilities.');

    lodashNode.dispatchEvent(new MouseEvent('mouseleave'));
    lodashNode.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    fixture.detectChanges();

    const aside = element(fixture).querySelector('aside[aria-label="Selected package details"]');
    expect(aside?.textContent).toContain('Lodash modular utilities.');
  });

  it('reveals transitive labels earlier on zoom and inverse-scales label size for legibility', () => {
    const manyItems = Array.from({ length: 65 }, (_, i) =>
      dependency({
        id: i + 1,
        name: `pkg-${i + 1}`,
        version: '1.0.0',
        isDirect: i === 0,
        dependsOn: i === 0 ? [2] : [],
      }),
    );

    const fixture = TestBed.createComponent(DependencyGraphComponent);
    fixture.componentRef.setInput('items', manyItems);
    fixture.componentRef.setInput('filter', { vulnerableOnly: false });
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.detectChanges();

    const svg = element(fixture).querySelector<SVGSVGElement>('svg[role="img"]')!;
    const transitiveLabel = () =>
      findNode(fixture, 'pkg-2')!.querySelector<SVGTextElement>('text.node-label')!;
    // Labels inherit their size from the nodes layer, so zooming writes one element.
    const labelFontPx = () =>
      Number.parseFloat(element(fixture).querySelector<SVGGElement>('g.nodes')!.style.fontSize);

    // At 50% zoom on a >60-node graph, transitive labels stay hidden while zoomed-out font size boosts gently.
    svg.dispatchEvent(new WheelEvent('wheel', { deltaY: 0 })); // ensure listener active
    const comp = fixture.componentInstance as unknown as {
      zoomScale: { set(v: number): void };
    };
    comp.zoomScale.set(0.5);
    fixture.detectChanges();
    expect(transitiveLabel().style.display).toBe('none');
    const zoomedOutFont = labelFontPx();
    expect(zoomedOutFont).toBeGreaterThan(11.5);

    // At 95% zoom (>= 90%), transitive labels become visible.
    comp.zoomScale.set(0.95);
    fixture.detectChanges();
    expect(transitiveLabel().style.display).toBe('');

    // At 250% zoom, SVG font-size shrinks inversely (~5.32px SVG -> ~13.3px on screen) and label stays high-contrast.
    comp.zoomScale.set(2.5);
    fixture.detectChanges();
    const zoomedInFont = labelFontPx();
    expect(zoomedInFont).toBeLessThan(6);
    expect(zoomedInFont * 2.5).toBeGreaterThan(12);
    expect(zoomedInFont * 2.5).toBeLessThanOrEqual(14);
    expect(transitiveLabel().getAttribute('fill')).toBe('var(--color-fg)');
  });
});
