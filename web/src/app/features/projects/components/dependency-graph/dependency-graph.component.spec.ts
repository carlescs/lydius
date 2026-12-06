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

  const searchInput = (fixture: ComponentFixture<DependencyGraphComponent>) =>
    element(fixture).querySelector<HTMLInputElement>(
      'input[aria-label="Search or filter packages in diagram"]',
    )!;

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
    const input = searchInput(fixture);
    input.value = 'mini';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    // All 3 nodes stay visible; only minimist is marked as a search match.
    expect(element(fixture).querySelectorAll('g.graph-node').length).toBe(3);
    expect(findNode(fixture, 'minimist')?.getAttribute('data-search-match')).toBe('true');
    expect(findNode(fixture, 'minimist')?.style.opacity).toBe('1');
    expect(findNode(fixture, 'lodash')?.getAttribute('data-search-match')).toBeNull();
    expect(findNode(fixture, 'lodash')?.style.opacity).toBe('0.22');
    expect(element(fixture).textContent).toContain('1 match');

    // Stepping to next match selects and opens the inspector for minimist.
    element(fixture).querySelector<HTMLButtonElement>('button[aria-label="Next match"]')!.click();
    fixture.detectChanges();
    expect(
      element(fixture).querySelector('aside[aria-label="Selected package details"]')?.textContent,
    ).toContain('minimist');

    // Clearing the search removes search highlights while preserving selection; closing details restores full opacity.
    element(fixture)
      .querySelector<HTMLButtonElement>('button[aria-label="Clear diagram search"]')!
      .click();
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
    const input = searchInput(fixture);
    input.value = 'mkdirp';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    const filterBtn = buttonByText(fixture, 'Filter');
    const depsBtn = buttonByText(fixture, 'Dependencies') as HTMLButtonElement;
    expect(depsBtn.disabled).toBe(true);

    // Filter without dependencies: only mkdirp is shown.
    filterBtn.click();
    fixture.detectChanges();
    expect(filterBtn.getAttribute('aria-pressed')).toBe('true');
    expect(depsBtn.disabled).toBe(false);
    expect(element(fixture).querySelectorAll('g.graph-node').length).toBe(1);
    expect(findNode(fixture, 'mkdirp')).toBeDefined();
    expect(findNode(fixture, 'minimist')).toBeUndefined();
    expect(element(fixture).querySelectorAll('line.graph-link').length).toBe(0);

    // Enable Dependencies: mkdirp and its outgoing dependency minimist are shown.
    depsBtn.click();
    fixture.detectChanges();
    expect(depsBtn.getAttribute('aria-pressed')).toBe('true');
    expect(element(fixture).querySelectorAll('g.graph-node').length).toBe(2);
    expect(findNode(fixture, 'mkdirp')?.getAttribute('data-search-match')).toBe('true');
    expect(findNode(fixture, 'minimist')?.getAttribute('data-search-match')).toBeNull();
    expect(element(fixture).querySelectorAll('line.graph-link').length).toBe(1);

    // Searching a non-existent name in Filter mode keeps the toolbar visible and offers recovery.
    input.value = 'nonexistent';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(element(fixture).textContent).toContain('No packages match');
    buttonByText(fixture, 'Show all packages').click();
    fixture.detectChanges();
    expect(element(fixture).querySelectorAll('g.graph-node').length).toBe(3);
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
    expect(findingLink?.getAttribute('href')).toBe('/analyses/a1/findings/10');

    updatedAside.querySelector<HTMLButtonElement>('button[aria-label="Close details"]')!.click();
    fixture.detectChanges();
    expect(element(fixture).querySelector('aside')).toBeNull();
  });

  it('shows a tooltip on hover and supports toolbar controls', () => {
    const fixture = render();

    const minimistNode = findNode(fixture, 'minimist')!;
    minimistNode.dispatchEvent(new MouseEvent('mouseenter'));
    fixture.detectChanges();

    expect(element(fixture).textContent).toContain('Depends on 0 · Required by 1');
    expect(element(fixture).textContent).toContain('1 advisory');

    minimistNode.dispatchEvent(new MouseEvent('mouseleave'));
    fixture.detectChanges();
    expect(element(fixture).textContent).not.toContain('Depends on 0 · Required by 1');

    const labelsBtn = buttonByText(fixture, 'Labels');
    expect(labelsBtn.getAttribute('aria-pressed')).toBe('false');
    labelsBtn.click();
    fixture.detectChanges();
    expect(labelsBtn.getAttribute('aria-pressed')).toBe('true');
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
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.detectChanges();

    const svg = element(fixture).querySelector<SVGSVGElement>('svg[role="img"]')!;
    const transitiveLabel = () =>
      findNode(fixture, 'pkg-2')!.querySelector<SVGTextElement>('text.node-label')!;

    // At 50% zoom on a >60-node graph, transitive labels stay hidden while zoomed-out font size boosts gently.
    svg.dispatchEvent(new WheelEvent('wheel', { deltaY: 0 })); // ensure listener active
    const comp = fixture.componentInstance as unknown as {
      zoomScale: { set(v: number): void };
    };
    comp.zoomScale.set(0.5);
    fixture.detectChanges();
    expect(transitiveLabel().style.display).toBe('none');
    const zoomedOutFont = Number.parseFloat(transitiveLabel().style.fontSize);
    expect(zoomedOutFont).toBeGreaterThan(11.5);

    // At 95% zoom (>= 90%), transitive labels become visible.
    comp.zoomScale.set(0.95);
    fixture.detectChanges();
    expect(transitiveLabel().style.display).toBe('');

    // At 250% zoom, SVG font-size shrinks inversely (~5.32px SVG -> ~13.3px on screen) and label stays high-contrast.
    comp.zoomScale.set(2.5);
    fixture.detectChanges();
    const zoomedInFont = Number.parseFloat(transitiveLabel().style.fontSize);
    expect(zoomedInFont).toBeLessThan(6);
    expect(zoomedInFont * 2.5).toBeGreaterThan(12);
    expect(zoomedInFont * 2.5).toBeLessThanOrEqual(14);
    expect(transitiveLabel().getAttribute('fill')).toBe('var(--color-fg)');
  });

  it('toggles full screen and shows a restore button (fallback mode and Escape)', async () => {
    const fixture = render();

    const fullScreenBtn = buttonByText(fixture, 'Full screen');
    expect(fullScreenBtn.getAttribute('aria-label')).toBe('Show diagram in full screen');

    fullScreenBtn.click();
    await fixture.whenStable();
    fixture.detectChanges();

    const card = element(fixture).firstElementChild as HTMLElement;
    expect(card.classList.contains('fixed')).toBe(true);
    expect(card.classList.contains('inset-0')).toBe(true);
    expect(document.body.style.overflow).toBe('hidden');

    const restoreBtn = buttonByText(fixture, 'Restore');
    expect(restoreBtn.getAttribute('aria-label')).toBe('Restore diagram');
    expect(element(fixture).textContent).not.toContain('Full screen');

    restoreBtn.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(card.classList.contains('fixed')).toBe(false);
    expect(document.body.style.overflow).toBe('');
    expect(buttonByText(fixture, 'Full screen')).toBeDefined();

    // Pressing Escape also restores from fallback fullscreen mode.
    buttonByText(fixture, 'Full screen').click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(buttonByText(fixture, 'Restore')).toBeDefined();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    await fixture.whenStable();
    fixture.detectChanges();
    expect(buttonByText(fixture, 'Full screen')).toBeDefined();
    expect(document.body.style.overflow).toBe('');
  });

  it('uses native Fullscreen API when supported and syncs with fullscreenchange', async () => {
    const fixture = render();
    const card = element(fixture).firstElementChild as HTMLElement;

    let fsElement: Element | null = null;
    const origFullscreenEnabled = Object.getOwnPropertyDescriptor(document, 'fullscreenEnabled');
    const origFullscreenElement = Object.getOwnPropertyDescriptor(document, 'fullscreenElement');
    const origExitFullscreen = Object.getOwnPropertyDescriptor(document, 'exitFullscreen');

    Object.defineProperty(document, 'fullscreenEnabled', { configurable: true, value: true });
    Object.defineProperty(document, 'fullscreenElement', {
      configurable: true,
      get: () => fsElement,
    });
    const exitSpy = vi.fn(async () => {
      fsElement = null;
      document.dispatchEvent(new Event('fullscreenchange'));
    });
    Object.defineProperty(document, 'exitFullscreen', { configurable: true, value: exitSpy });

    const requestSpy = vi.fn(async () => {
      fsElement = card;
      document.dispatchEvent(new Event('fullscreenchange'));
    });
    card.requestFullscreen = requestSpy;

    try {
      buttonByText(fixture, 'Full screen').click();
      await fixture.whenStable();
      fixture.detectChanges();

      expect(requestSpy).toHaveBeenCalledTimes(1);
      expect(buttonByText(fixture, 'Restore')).toBeDefined();

      buttonByText(fixture, 'Restore').click();
      await fixture.whenStable();
      fixture.detectChanges();

      expect(exitSpy).toHaveBeenCalledTimes(1);
      expect(buttonByText(fixture, 'Full screen')).toBeDefined();
    } finally {
      if (origFullscreenEnabled) {
        Object.defineProperty(document, 'fullscreenEnabled', origFullscreenEnabled);
      } else {
        delete (document as unknown as Record<string, unknown>)['fullscreenEnabled'];
      }
      if (origFullscreenElement) {
        Object.defineProperty(document, 'fullscreenElement', origFullscreenElement);
      } else {
        delete (document as unknown as Record<string, unknown>)['fullscreenElement'];
      }
      if (origExitFullscreen) {
        Object.defineProperty(document, 'exitFullscreen', origExitFullscreen);
      } else {
        delete (document as unknown as Record<string, unknown>)['exitFullscreen'];
      }
    }
  });
});
