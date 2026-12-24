import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ListPlace, ListPlaceService, RETURN_TO_LIST } from './list-place.service';

const place: ListPlace = {
  mode: null,
  groups: { Injection: true },
  groupLimits: {},
  repeats: [],
  findingId: 7,
  top: 200,
  scrollY: 1000,
};

describe('ListPlaceService', () => {
  let service: ListPlaceService;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter([{ path: '**', children: [] }])] });
    service = TestBed.inject(ListPlaceService);
    router = TestBed.inject(Router);
    service.remember('list', place);
  });

  it('gives the place back to a list that is returned to with its link', async () => {
    await router.navigateByUrl('/list', { state: RETURN_TO_LIST });

    expect(service.placeIn('other')).toBeNull();
    expect(service.placeIn('list')).toEqual(place);
  });

  it('starts at the top when the list is opened any other way', async () => {
    await router.navigateByUrl('/list');
    expect(service.placeIn('list')).toBeNull();
  });

  it('scrolls until the finding is where it was, unless the user scrolls', () => {
    let frame: FrameRequestCallback | null = null;
    vi.spyOn(window, 'requestAnimationFrame').mockImplementation((callback) => {
      frame = callback;
      return 1;
    });
    vi.spyOn(window, 'cancelAnimationFrame').mockImplementation(() => (frame = null));
    const scrollTo = vi.spyOn(window, 'scrollTo').mockImplementation(() => undefined);
    const link = document.createElement('a');
    vi.spyOn(link, 'getBoundingClientRect').mockReturnValue({ top: 900 } as DOMRect);

    service.restoreScroll(place, () => link);
    frame!(performance.now());
    expect(scrollTo).toHaveBeenCalledWith(0, window.scrollY + 700);
    expect(frame).not.toBeNull();

    window.dispatchEvent(new Event('wheel'));
    expect(frame).toBeNull();
    vi.restoreAllMocks();
  });
});
