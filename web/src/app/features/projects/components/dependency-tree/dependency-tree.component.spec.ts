import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { dependency } from '../../../../testing/fixtures';
import { DependencyFilter } from '../../models/dependency.model';
import { DependencyTreeComponent } from './dependency-tree.component';

describe('DependencyTreeComponent', () => {
  const items = [
    dependency({ id: 1, name: 'mkdirp', dependsOn: [2] }),
    dependency({
      id: 2,
      name: 'minimist',
      isDirect: false,
      dependsOn: [1],
      advisories: [{ id: 'GHSA-1', severity: 'High', findingId: 10 }],
    }),
    dependency({ id: 3, name: 'lodash' }),
  ];

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [DependencyTreeComponent],
      providers: [provideRouter([])],
    });
  });

  function render(filter: DependencyFilter = { vulnerableOnly: false }) {
    const fixture = TestBed.createComponent(DependencyTreeComponent);
    fixture.componentRef.setInput('items', items);
    fixture.componentRef.setInput('filter', filter);
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.detectChanges();
    return fixture;
  }

  /** Each line as its level and its texts, separated by spaces. */
  const lines = (fixture: ComponentFixture<DependencyTreeComponent>) =>
    [...(fixture.nativeElement as HTMLElement).querySelectorAll('[role=treeitem]')].map((li) => {
      const texts: string[] = [];
      const walker = document.createTreeWalker(li, NodeFilter.SHOW_TEXT);
      while (walker.nextNode()) {
        const text = walker.currentNode.textContent!.trim();
        if (text) texts.push(text);
      }
      return `${li.getAttribute('aria-level')} ${texts.join(' ')}`;
    });

  it('shows the direct dependencies closed, and opens them on click', () => {
    const fixture = render();
    expect(lines(fixture)).toEqual(['1 lodash 4.17.20', '1 mkdirp 4.17.20 !']);

    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('button[aria-label="Open mkdirp"]')!
      .click();
    fixture.detectChanges();

    expect(lines(fixture)).toEqual([
      '1 lodash 4.17.20',
      '1 mkdirp 4.17.20 !',
      '2 minimist 4.17.20 ! High',
    ]);

    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('button[aria-label="Open minimist"]')!
      .click();
    fixture.detectChanges();
    expect(lines(fixture).at(-1)).toBe('3 mkdirp 4.17.20 (circular) !');
    const link = (fixture.nativeElement as HTMLElement).querySelector('a');
    expect(link?.getAttribute('href')).toBe('/projects/p1/analyses/a1/findings/10');
  });

  it('opens the way to the packages that match the filter, and hides the rest', () => {
    const fixture = render({ query: 'minimist', vulnerableOnly: false });

    expect(lines(fixture)).toEqual([
      '1 mkdirp 4.17.20 !',
      '2 minimist 4.17.20 ! High',
      '3 mkdirp 4.17.20 (circular) !',
    ]);

    const collapse = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].find(
      (b) => b.textContent?.trim() === 'Collapse all',
    )!;
    collapse.click();
    fixture.detectChanges();
    expect(lines(fixture)).toEqual(['1 mkdirp 4.17.20 !']);
  });

  it('keeps only direct dependencies at the top, and groups packages none leads to', () => {
    const fixture = TestBed.createComponent(DependencyTreeComponent);
    fixture.componentRef.setInput('items', [
      dependency({ id: 1, name: 'lodash' }),
      dependency({ id: 2, name: 'orphan', isDirect: false, dependsOn: [3] }),
      dependency({ id: 3, name: 'leaf', isDirect: false }),
      dependency({
        id: 4,
        name: 'Newtonsoft.Json',
        ecosystem: 'NuGet',
        manifestPath: 'Api/Api.csproj',
      }),
    ]);
    fixture.componentRef.setInput('filter', { vulnerableOnly: false });
    fixture.componentRef.setInput('projectId', 'p1');
    fixture.componentRef.setInput('analysisId', 'a1');
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect([...element.querySelectorAll('h2')].map((h) => h.textContent?.trim())).toEqual([
      'npm',
      'NuGet',
    ]);
    expect(lines(fixture)).toEqual([
      '1 lodash 4.17.20',
      '1 Other transitive packages (1, not reached from a direct dependency)',
      '1 Newtonsoft.Json 4.17.20',
    ]);

    element
      .querySelector<HTMLButtonElement>('button[aria-label="Open other transitive packages"]')!
      .click();
    fixture.detectChanges();
    expect(lines(fixture).slice(1, 3)).toEqual([
      '1 Other transitive packages (1, not reached from a direct dependency)',
      '2 orphan 4.17.20',
    ]);

    fixture.componentRef.setInput('filter', { ecosystem: 'NuGet', vulnerableOnly: false });
    fixture.detectChanges();
    expect(lines(fixture)).toEqual(['1 Newtonsoft.Json 4.17.20']);
    expect(element.querySelector('h2')).toBeNull();
  });

  it('says when nothing matches', () => {
    const fixture = render({ query: 'nothing', vulnerableOnly: false });

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'No dependencies match these filters.',
    );
  });
});
