import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';

import { RoundCandidatesComponent } from './round-candidates-component';
import { environment } from '../../../environments/environment';

describe('RoundCandidatesComponent', () => {
  let fixture: ComponentFixture<RoundCandidatesComponent>;
  let component: RoundCandidatesComponent;
  let http: HttpTestingController;
  const jobId = '0123456789abcdef01234567';
  const selectionRoundId = '00000000-0000-0000-0000-000000000010';
  const processId = '00000000-0000-0000-0000-000000000001';
  const candidateProfileId = '00000000-0000-0000-0000-000000000002';
  const candidatesUrl =
    `${environment.recruitmentApiUrl}/Candidate/round/${selectionRoundId}`;
  const processUrl =
    `${environment.recruitmentApiUrl}/Recruitment/job/${jobId}`;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RoundCandidatesComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({ jobId, selectionRoundId })
            }
          }
        },
        {
          provide: MatDialog,
          useValue: {
            open: vi.fn(() => ({
              afterClosed: () => of(true)
            }))
          }
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(RoundCandidatesComponent);
    component = fixture.componentInstance;
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('advances a candidate and reloads the current round', () => {
    fixture.detectChanges();
    http.expectOne(processUrl).flush({
      id: processId,
      companyId: '00000000-0000-0000-0000-000000000004',
      jobId,
      isActive: true,
      rounds: [
        { id: '00000000-0000-0000-0000-000000000010', title: 'Screening', orderIndex: 0 },
        { id: '00000000-0000-0000-0000-000000000011', title: 'Interview', orderIndex: 1 }
      ]
    });
    http.expectOne(candidatesUrl).flush([
      {
        id: '00000000-0000-0000-0000-000000000003',
        candidateProfileId,
        recruitmentProcessId: processId,
        currentSelectionRoundId: selectionRoundId,
        status: 'InProgress'
      }
    ]);
    http.match(request =>
      request.url.startsWith(`${environment.recruitmentApiUrl}/Interview/`)
    ).forEach(request => request.flush(
      { detail: 'No interview schedule.' },
      { status: 404, statusText: 'Not Found' }
    ));
    fixture.detectChanges();

    component.advanceCandidate(component.candidates()[0]);

    const advanceRequest = http.expectOne(
      `${environment.recruitmentApiUrl}/Candidate/advance`
    );
    expect(advanceRequest.request.method).toBe('POST');
    expect(advanceRequest.request.body).toEqual({
      candidateProfileId,
      recruitmentProcessId: processId
    });
    advanceRequest.flush({
      id: '00000000-0000-0000-0000-000000000003',
      candidateProfileId,
      recruitmentProcessId: processId,
      currentSelectionRoundId: '00000000-0000-0000-0000-000000000011',
      status: 'InProgress'
    });

    http.expectOne(candidatesUrl).flush([]);
  });

  it('shows a safe error if advancement cannot be confirmed', () => {
    fixture.detectChanges();
    http.expectOne(processUrl).flush({
      id: processId,
      companyId: '00000000-0000-0000-0000-000000000004',
      jobId,
      isActive: true,
      rounds: [
        { id: '00000000-0000-0000-0000-000000000010', title: 'Screening', orderIndex: 0 },
        { id: '00000000-0000-0000-0000-000000000011', title: 'Interview', orderIndex: 1 }
      ]
    });
    http.expectOne(candidatesUrl).flush([
      {
        id: '00000000-0000-0000-0000-000000000003',
        candidateProfileId,
        recruitmentProcessId: processId,
        currentSelectionRoundId: selectionRoundId,
        status: 'InProgress'
      }
    ]);
    http.match(request =>
      request.url.startsWith(`${environment.recruitmentApiUrl}/Interview/`)
    ).forEach(request => request.flush(
      { detail: 'No interview schedule.' },
      { status: 404, statusText: 'Not Found' }
    ));
    fixture.detectChanges();

    component.advanceCandidate(component.candidates()[0]);

    const advanceRequest = http.expectOne(
      `${environment.recruitmentApiUrl}/Candidate/advance`
    );
    advanceRequest.flush(
      { detail: 'PRIVATE SERVER DETAIL' },
      { status: 409, statusText: 'Conflict' }
    );

    expect(component.error()).toBe(
      'The recruitment process is inactive or the candidate is no longer in progress.'
    );
  });
});
