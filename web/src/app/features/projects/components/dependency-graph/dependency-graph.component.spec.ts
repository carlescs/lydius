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

  it('renders nodes and directed links for all packages', () => {
    const fixture = render();

    const nodes = element(fixture).querySelectorAll('g.graph-node');
    const links = element(fixture).querySelectorAll('line.graph-link');
    expect(nodes.length).toBe(3);
    expect(links.length).toBe(1);
    expect(element(fixture).querySelector('svg[role="img"]')?.getAttribute('aria-label')).toContain(
      '3 packages and 1 dependency relationships, 1 with advisories',
    );
    // All node circles should have finite numeric transform coordinates from the gravity simulation.
    for (const node of nodes) {
      expect(node.getAttribute('transform')).toMatch(/^translate\(-?\d+(\.\d+)?,-?\d+(\.\d+)?\)$/);
    }
  });

  it('filters the diagram and shows an empty message when nothing matches', () => {
    const fixture = render({ vulnerableOnly: true });
    expect(element(fixture).querySelectorAll('g.graph-node').length).toBe(2);
    expect(element(fixture).querySelectorAll('line.graph-link').length).toBe(1);

    fixture.componentRef.setInput('filter', { query: 'missing', vulnerableOnly: false });
    fixture.detectChanges();
    expect(element(fixture).textContent).toContain('No dependencies match these filters.');
    expect(element(fixture).querySelector('svg')).toBeNull();
  });

  it('opens the package inspector on click and navigates to connected packages', () => {
    const fixture = render();

    const mkdirpNode = [...element(fixture).querySelectorAll<SVGGElement>('g.graph-node')].find(
      (n) => n.getAttribute('aria-label')?.startsWith('mkdirp '),
    )!;
    mkdirpNode.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    fixture.detectChanges();

    const aside = element(fixture).querySelector('aside[aria-label="Selected package details"]');
    expect(aside).not.toBeNull();
    expect(aside?.textContent).toContain('mkdirp');
    expect(aside?.textContent).toContain('Depends on (1)');
    expect(aside?.textContent).toContain('minimist');

    // Click minimist inside Depends on list to jump selection to minimist.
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

    const minimistNode = [...element(fixture).querySelectorAll<SVGGElement>('g.graph-node')].find(
      (n) => n.getAttribute('aria-label')?.startsWith('minimist '),
    )!;
    minimistNode.dispatchEvent(new MouseEvent('mouseenter'));
    fixture.detectChanges();

    expect(element(fixture).textContent).toContain('Depends on 0 · Required by 1');
    expect(element(fixture).textContent).toContain('1 advisory');

    minimistNode.dispatchEvent(new MouseEvent('mouseleave'));
    fixture.detectChanges();
    expect(element(fixture).textContent).not.toContain('Depends on 0 · Required by 1');

    const labelBtn = [...element(fixture).querySelectorAll('button')].find((b) =>
      b.textContent?.includes('All labels'),
    )!;
    labelBtn.click();
    fixture.detectChanges();
    expect(labelBtn.textContent?.trim()).toBe('Auto labels');
  });
});
