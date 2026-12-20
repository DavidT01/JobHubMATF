import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatPaginator } from '@angular/material/paginator';
import { MatSelect } from '@angular/material/select';
import { By } from '@angular/platform-browser';
import { EmployerApplicationDto } from '../../core/models/employer-application-dto';
import { environment } from '../../../environments/environment';
import { EmployerApplicationsComponent } from './employer-applications-component';

describe('EmployerApplicationsComponent', () => {
  const job = 'aaaaaaaaaaaaaaaaaaaaaaaa';
  const url = (id = job, page = 1, size = 20) => `/api/applications/jobs/${id}?pageNumber=${page}&pageSize=${size}`;
  const item = (overrides: Partial<EmployerApplicationDto> = {}): EmployerApplicationDto => ({
    id: 'application-1', jobId: job, candidateId: 'candidate-1', candidateName: 'Ana Test',
    coverLetter: 'First line\nSecond line', status: 'InReview',
    submittedAtUtc: '2026-09-02T10:00:00Z', updatedAtUtc: '2026-09-03T10:00:00Z',
    cvStatus: 'Available', ...overrides,
  });
  let fixture: ComponentFixture<EmployerApplicationsComponent>;
  let http: HttpTestingController;
  const content = () => fixture.nativeElement.textContent as string;
  const statusChips = () => Array.from(
    fixture.nativeElement.querySelectorAll('.status-chip') as NodeListOf<HTMLElement>,
  ).map(chip => chip.textContent?.trim());
  const respond = (items = [item()], totalCount = items.length, requestUrl = url()) => {
    http.expectOne(requestUrl).flush({ items, totalCount, pageNumber: 1, pageSize: 20 });
    fixture.detectChanges();
  };
  const click = (label: string) => {
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
    const button = buttons.find(button => button.textContent?.trim() === label);
    expect(button).toBeDefined();
    button!.click(); fixture.detectChanges();
  };
  const cvButton = () => (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[])
    .find(button => button.textContent?.trim().startsWith('Open current CV'));
  const cvUrl = (profileId = 'candidate-1') => `${environment.profileApiUrl}/candidate-profiles/${profileId}/cv`;
  const changeSelect = (index: number, value: string) => {
    const select = fixture.debugElement.queryAll(By.directive(MatSelect))[index];
    select.triggerEventHandler('selectionChange', { value });
    fixture.detectChanges();
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EmployerApplicationsComponent], providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(EmployerApplicationsComponent);
    fixture.componentRef.setInput('jobId', ` ${job.toUpperCase()} `);
    fixture.detectChanges();
  });
  afterEach(() => http.verify());

  it('loads the normalized job, shows read-only details and a current CV button', () => {
    expect(content()).toContain('Loading applications');
    respond();
    expect(content()).toContain('Ana Test');
    expect(content()).toContain('candidate-1');
    expect(statusChips()).toContain('In review');
    expect(content()).toContain('First line\nSecond line');
    expect(fixture.nativeElement.querySelectorAll('time').length).toBe(2);
    expect(cvButton()).toBeDefined();
    expect(fixture.nativeElement.querySelector('a')).toBeNull();
    expect(fixture.nativeElement.querySelector('mat-card mat-select')).toBeNull();
    expect(content()).toContain('Move to interview');
    expect(content()).toContain('Accept');
    expect(content()).toContain('Reject');
    expect(content()).not.toContain('Move to review');
  });

  it('offers only valid first and terminal status transitions', () => {
    respond([
      item({ id: 'submitted', status: 'Submitted' }),
      item({ id: 'accepted', status: 'Accepted' }),
    ]);
    const cards = Array.from(fixture.nativeElement.querySelectorAll('mat-card')) as HTMLElement[];
    expect(cards[0].textContent).toContain('Move to review');
    expect(cards[0].textContent).toContain('Reject');
    expect(cards[0].textContent).not.toContain('Accept');
    expect(cards[1].textContent).toContain('reached a final status');
    expect(cards[1].querySelector('.status-actions')).toBeNull();
  });

  it('prevents duplicate changes and reloads the current job after success', () => {
    respond([item({ status: 'Submitted' })]);
    click('Move to review');
    const request = http.expectOne('/api/applications/application-1/status');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ status: 'InReview' });
    const action = (Array.from(
      fixture.nativeElement.querySelectorAll('button'),
    ) as HTMLButtonElement[]).find(button => button.textContent?.trim() === 'Move to review')!;
    expect(action.disabled).toBe(true);
    expect(fixture.nativeElement.querySelector('mat-card mat-progress-bar')).not.toBeNull();
    action.click();
    http.expectNone('/api/applications/application-1/status');

    request.flush(null, { status: 204, statusText: 'No Content' });
    fixture.detectChanges();
    expect(content()).toContain('Loading applications');
    respond([item({ status: 'InReview' })]);
    expect(statusChips()).toContain('In review');
  });

  it('shows a safe status error and allows a deliberate retry', () => {
    respond([item({ status: 'Interview' })]);
    click('Accept');
    http.expectOne('/api/applications/application-1/status').flush(
      { detail: 'PRIVATE SERVER DETAIL' }, { status: 409, statusText: 'Conflict' },
    );
    fixture.detectChanges();
    expect(content()).toContain('changed. Refresh the list and try again');
    expect(content()).not.toContain('PRIVATE SERVER DETAIL');
    click('Accept');
    http.expectOne('/api/applications/application-1/status').flush(
      null, { status: 204, statusText: 'No Content' },
    );
    respond([item({ status: 'Accepted' })]);
    expect(content()).toContain('reached a final status');
  });

  it('renders all CV absence states and null details without a CV button', () => {
    respond([
      item({ id: '1', cvStatus: 'Missing', candidateName: null, coverLetter: null }),
      item({ id: '2', cvStatus: 'ProfileMissing' }),
      item({ id: '3', cvStatus: 'ProfileReferenceMissing' }),
    ]);
    for (const text of ['no current CV', 'no longer available', 'no profile reference', 'Candidate profile', 'No cover letter provided']) {
      expect(content()).toContain(text);
    }
    expect(cvButton()).toBeUndefined();
  });

  it('opens the current CV through an authenticated download by candidate profile', () => {
    const tab = { location: { href: '' }, close: vi.fn() };
    vi.spyOn(window, 'open').mockReturnValue(tab as unknown as Window);
    URL.createObjectURL = vi.fn(() => 'blob:cv');
    URL.revokeObjectURL = vi.fn();
    respond();

    cvButton()!.click();

    const request = http.expectOne(cvUrl());
    expect(request.request.method).toBe('GET');
    expect(request.request.responseType).toBe('blob');
    request.flush(new Blob(['cv'], { type: 'application/pdf' }));
    expect(tab.location.href).toBe('blob:cv');
    vi.restoreAllMocks();
  });

  it('shows an error when the CV cannot be opened', () => {
    const tab = { location: { href: '' }, close: vi.fn() };
    vi.spyOn(window, 'open').mockReturnValue(tab as unknown as Window);
    respond();

    cvButton()!.click();
    http.expectOne(cvUrl()).flush(new Blob(), { status: 403, statusText: 'Forbidden' });
    fixture.detectChanges();

    expect(tab.close).toHaveBeenCalled();
    expect(content()).toContain('The CV could not be opened');
    vi.restoreAllMocks();
  });

  it('escapes candidate and letter content instead of rendering HTML', () => {
    respond([item({ candidateName: '<img src=x onerror=alert(1)>', coverLetter: '<script>alert(1)</script>' })]);
    expect(content()).toContain('<script>alert(1)</script>');
    expect(fixture.nativeElement.querySelector('img, script')).toBeNull();
  });

  it('distinguishes the empty state and allows a refresh', () => {
    respond([]);
    expect(content()).toContain('No applications for this job yet.');
    expect(fixture.nativeElement.querySelector('mat-paginator')).toBeNull();
    click('Refresh applications');
    respond([item()]);
    expect(cvButton()).toBeDefined();
  });

  it.each([
    [400, 'selection is invalid', false], [401, 'sign in again', false],
    [403, 'do not have permission', false], [404, 'could not be found', false],
    [503, 'temporarily unavailable', true], [500, 'could not be loaded', true],
  ] as const)('handles %s without exposing server details or a false empty result', (status, message, retry) => {
    http.expectOne(url()).flush({ detail: 'PRIVATE DETAIL' }, { status, statusText: 'Error' });
    fixture.detectChanges();
    expect(content()).toContain(message);
    expect(content()).not.toContain('PRIVATE DETAIL');
    expect(content()).not.toContain('No applications');
    expect(content().includes('Try again')).toBe(retry);
    expect(fixture.nativeElement.querySelector('[role="alert"]')).not.toBeNull();
  });

  it('recovers from a network error on explicit retry', () => {
    http.expectOne(url()).error(new ProgressEvent('error')); fixture.detectChanges();
    expect(content()).toContain('Check your connection');
    click('Try again'); respond();
    expect(content()).toContain('Ana Test');
  });

  it('paginates and recovers from an empty later page', () => {
    respond([item()], 21);
    const paginator = fixture.debugElement.query(By.directive(MatPaginator)).componentInstance as MatPaginator;
    paginator.page.emit({ pageIndex: 1, pageSize: 20, length: 21 });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('mat-card')).toBeNull();
    respond([], 1, url(job, 2));
    expect(content()).toContain('no applications on this page');
    click('Back to first page'); respond();
  });

  it('filters, sorts, resets pagination and cancels stale requests', () => {
    respond([item()], 100);
    const paginator = fixture.debugElement.query(By.directive(MatPaginator)).componentInstance as MatPaginator;
    paginator.page.emit({ pageIndex: 1, pageSize: 20, length: 100 });
    const oldPage = http.expectOne(url(job, 2));

    changeSelect(0, 'Interview');
    expect(oldPage.cancelled).toBe(true);
    const oldFilter = http.expectOne(`${url()}&status=Interview`);
    changeSelect(1, 'UpdatedAtUtc');
    expect(oldFilter.cancelled).toBe(true);
    const oldSort = http.expectOne(`${url()}&status=Interview&sortBy=UpdatedAtUtc`);
    changeSelect(2, 'Asc');
    expect(oldSort.cancelled).toBe(true);
    http.expectOne(`${url()}&status=Interview&sortBy=UpdatedAtUtc&sortDirection=Asc`).flush({
      items: [], totalCount: 0, pageNumber: 1, pageSize: 20,
    });
    fixture.detectChanges();
    expect(content()).toContain('No applications match this status.');
    expect(content()).not.toContain('No applications for this job yet.');
  });

  it('resets pagination and cancels the previous job when the input changes', () => {
    respond([item()], 100);
    const paginator = fixture.debugElement.query(By.directive(MatPaginator)).componentInstance as MatPaginator;
    paginator.page.emit({ pageIndex: 1, pageSize: 50, length: 100 });
    const old = http.expectOne(url(job, 2, 50));
    const nextJob = 'bbbbbbbbbbbbbbbbbbbbbbbb';
    fixture.componentRef.setInput('jobId', nextJob); fixture.detectChanges();
    expect(old.cancelled).toBe(true);
    respond([], 0, url(nextJob));
    expect(content()).not.toContain('Ana Test');
  });

  it('cancels old work and sends no request for an invalid job', () => {
    const old = http.expectOne(url());
    fixture.componentRef.setInput('jobId', '../invalid'); fixture.detectChanges();
    expect(old.cancelled).toBe(true);
    expect(content()).toContain('Select a valid job');
    http.expectNone(() => true);
  });

  it('cancels pending work on destruction', () => {
    const request = http.expectOne(url()); fixture.destroy(); expect(request.cancelled).toBe(true);
  });
});
