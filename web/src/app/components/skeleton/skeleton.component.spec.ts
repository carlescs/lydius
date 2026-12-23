import { TestBed } from '@angular/core/testing';
import { SkeletonComponent } from './skeleton.component';

describe('SkeletonComponent', () => {
  it('says it is loading and draws the rows asked for', async () => {
    const fixture = TestBed.createComponent(SkeletonComponent);
    fixture.componentRef.setInput('shape', 'table');
    fixture.componentRef.setInput('rows', 4);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('[role="status"]')?.textContent).toContain('Loading…');
    expect(element.querySelectorAll('.divide-y > div')).toHaveLength(4);
  });
});
