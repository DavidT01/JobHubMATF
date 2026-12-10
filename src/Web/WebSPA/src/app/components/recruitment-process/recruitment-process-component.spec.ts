import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';

import { RecruitmentProcessComponent } from './recruitment-process-component';
import { environment } from '../../../environments/environment';

describe('RecruitmentProcessComponent', () => {
  let component: RecruitmentProcessComponent;
  let fixture: ComponentFixture<RecruitmentProcessComponent>;
  let http: HttpTestingController;
  const jobId = '0123456789abcdef01234567';
  const processUrl = `${environment.recruitmentApiUrl}/Recruitment/job/${jobId}`;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RecruitmentProcessComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ jobId }) } }
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(RecruitmentProcessComponent);
    component = fixture.componentInstance;
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('shows empty state for a missing process', () => {
    fixture.detectChanges();
    http.expectOne(processUrl).flush(
      { detail: 'Recruitment process was not found.' },
      { status: 404, statusText: 'Not Found' }
    );
    fixture.detectChanges();

    expect(component.process()).toBeNull();
    expect(component.error()).toBeNull();
  });

  it('creates a process with only the job id', () => {
    fixture.detectChanges();
    http.expectOne(processUrl).flush({}, { status: 404, statusText: 'Not Found' });

    component.initializeProcess();

    const createRequest = http.expectOne(`${environment.recruitmentApiUrl}/Recruitment`);
    expect(createRequest.request.method).toBe('POST');
    expect(createRequest.request.body).toEqual({ jobId });
    createRequest.flush(
      '00000000-0000-0000-0000-000000000001',
      { status: 201, statusText: 'Created' }
    );
    http.expectOne(processUrl).flush({
      id: '00000000-0000-0000-0000-000000000001',
      companyId: '00000000-0000-0000-0000-000000000002',
      jobId,
      isActive: false,
      rounds: []
    });
  });

  it('shows a safe authorization error', () => {
    fixture.detectChanges();
    http.expectOne(processUrl).flush(
      { detail: 'PRIVATE SERVER DETAIL' },
      { status: 403, statusText: 'Forbidden' }
    );
    fixture.detectChanges();

    expect(component.error()).toBe('You do not have permission to manage this recruitment process.');
  });

  it('activates an existing process', () => {
    fixture.detectChanges();
    const processId = '00000000-0000-0000-0000-000000000001';
    http.expectOne(processUrl).flush({
      id: processId,
      companyId: '00000000-0000-0000-0000-000000000002',
      jobId,
      isActive: false,
      rounds: [{ id: '00000000-0000-0000-0000-000000000003', title: 'Screening', orderIndex: 1 }]
    });
    fixture.detectChanges();

    component.activateProcess();

    const request = http.expectOne(
      `${environment.recruitmentApiUrl}/Recruitment/${processId}/activate`
    );
    expect(request.request.method).toBe('POST');
    request.flush({
      id: processId,
      companyId: '00000000-0000-0000-0000-000000000002',
      jobId,
      isActive: true,
      rounds: [{ id: '00000000-0000-0000-0000-000000000003', title: 'Screening', orderIndex: 1 }]
    });

    expect(component.process()?.isActive).toBe(true);
  });
});
