import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';

import { RecruitmentProcessService } from './recruitment-process-service';
import { environment } from '../../../../environments/environment';

describe('RecruitmentProcessService', () => {
  let service: RecruitmentProcessService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(RecruitmentProcessService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('creates a process with only jobId', () => {
    service.createProcess({ jobId: '0123456789abcdef01234567' }).subscribe();

    const request = http.expectOne(`${environment.recruitmentApiUrl}/Recruitment`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ jobId: '0123456789abcdef01234567' });
    request.flush('00000000-0000-0000-0000-000000000001');
  });

  it('activates a process by process id', () => {
    const processId = '00000000-0000-0000-0000-000000000001';
    service.activateProcess(processId).subscribe();

    const request = http.expectOne(
      `${environment.recruitmentApiUrl}/Recruitment/${processId}/activate`
    );
    expect(request.request.method).toBe('POST');
    request.flush({ id: processId, isActive: true, rounds: [] });
  });
});
