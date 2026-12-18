import { of, Subject } from 'rxjs';

import { openFileInNewTab } from './open-file-in-new-tab';

describe('openFileInNewTab', () => {
  const file = new Blob(['cv'], { type: 'application/pdf' });

  beforeEach(() => {
    URL.createObjectURL = vi.fn(() => 'blob:cv');
    URL.revokeObjectURL = vi.fn();
  });
  afterEach(() => vi.restoreAllMocks());

  it('opens the tab before the download and shows the file in it', () => {
    const tab = { location: { href: '' }, close: vi.fn() };
    const open = vi.spyOn(window, 'open').mockReturnValue(tab as unknown as Window);
    const file$ = new Subject<Blob>();

    openFileInNewTab(file$, 'cv.pdf', vi.fn());
    expect(open).toHaveBeenCalledWith('', '_blank');
    expect(tab.location.href).toBe('');

    file$.next(file);
    expect(URL.createObjectURL).toHaveBeenCalledWith(file);
    expect(tab.location.href).toBe('blob:cv');
  });

  it('downloads the file when the browser blocks the new tab', () => {
    vi.spyOn(window, 'open').mockReturnValue(null);
    let clicked: HTMLAnchorElement | undefined;
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (this: HTMLAnchorElement) {
      clicked = this;
    });

    openFileInNewTab(of(file), 'cv.pdf', vi.fn());

    expect(clicked?.href).toBe('blob:cv');
    expect(clicked?.download).toBe('cv.pdf');
  });

  it('closes the tab and reports the error when the download fails', () => {
    const tab = { location: { href: '' }, close: vi.fn() };
    vi.spyOn(window, 'open').mockReturnValue(tab as unknown as Window);
    const onError = vi.fn();
    const file$ = new Subject<Blob>();

    openFileInNewTab(file$, 'cv.pdf', onError);
    file$.error(new Error('403'));

    expect(tab.close).toHaveBeenCalled();
    expect(onError).toHaveBeenCalled();
    expect(URL.createObjectURL).not.toHaveBeenCalled();
  });
});
